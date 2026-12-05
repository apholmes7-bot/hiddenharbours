/* NINE MILE CREEK, WORK VEHICLES (REFERENCE): A COMPACT TRACTOR WITH PALLET FORKS, A WAREHOUSE FORKLIFT AND A 48 x 40 PALLET
   (kinds on NmcStores' builder). Load after parts.js. Each is drawn parked, forks down, no driver, no lamp lit. The nose (the forks'
   end) points south (-n), as on the cars, so dir 4 shows the forks to the camera. The origin is the ground centre, half way between the
   axles on the centreline: the picture's pivot. The pallet's origin is the middle of its footprint on the ground; its 40 in ends face
   n (the full fork openings), its 48 in sides face e (the notched stringers).
   Every number a reader needs is in the tables below (WORK, PALLET) and goes out through vehicles.data.json. Real sizes:
     wvTractor   a compact utility tractor, about 35 hp, four-wheel drive, open station with a fold-up roll bar, a front loader on side
                 towers carrying a pallet fork frame with 1.07 m (42 in) forks. Rear tyres about 1.05 m, front about 0.66 m, on a 1.80 m
                 wheelbase; 4.42 x 1.61 (over the fenders) x 2.35 m with the forks down and the roll bar up
     wvForklift  a counterbalance warehouse forklift, 2,500 kg (5,000 lb) at a 500 mm load centre, cushion tyres (front 21 x 7 x 15,
                 rear 16 x 6 x 10.5), a two-stage mast, an overhead guard, an LPG cylinder on the counterweight, 1.07 m (42 in) forks;
                 1.37 m wheelbase; 3.40 m with the forks (2.33 m to the fork face) x 1.07 x 2.10 m
     wvPallet    a standard 48 x 40 in (1219 x 1016 mm) stringer pallet: three 38 x 89 mm stringers along the 48 in, notched twice each,
                 seven top deck boards and five bottom deck boards 19 mm thick; 127 mm high. Partial four-way: forks go in fully from the
                 40 in ends and through the notches from the 48 in sides
   Thin parts are drawn at least two pixels wide or tall from the camera (6 cm and up), so nothing comes out a one-pixel line. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, WV = root.NmcWorkVehicles; if (!NS || !WV) throw new Error('work.js: load nmcStores.js and parts.js first');
  const { F, box, flat, stick } = NS.lib, { hcyl, beam } = WV.lib, B = NS.B, K = NS.KINDS;
  const ARCH = { r: 1.25, crown: 1.3 };   // as the cars': the body comes down over the top of each wheel it covers

  /* the two machines. Lengths along the body are n (the nose at -n); `forward` in the data is -n. axles: [n, wheel radius, tyre width,
     outer half track, steers, drives]; mast: the fork's lowered and raised height (the blade's top at the heel); forks: the heel (where
     the blade's top meets the shank's front face) at its n, the blade length, the blade's section, the centres of the two forks;
     seat: the seat reference point (where cushion meets backrest, on the centreline) */
  const WORK = {
    wvTractor: { label: 'A compact utility tractor with a loader and pallet forks, parked', L: 4.42, W: 1.61, H: 2.35, roof: 2.35, nFront: -2.87, nRear: 1.55,
      axles: [{ axle: 'front', n: -0.9, R: 0.33, tw: 0.2, half: 0.7, steers: true, drives: true }, { axle: 'rear', n: 0.9, R: 0.525, tw: 0.3, half: 0.775, steers: false, drives: true }],
      mast: { kind: 'front loader arms on side towers (the forks ride an arc about the tower pins)', lowered: 0.045, raised: 2.4 },
      forks: { heelN: -1.8, blade: 1.07, width: 0.1, thick: 0.045, shankH: 0.62, centres: 0.6 }, seat: { n: 0.88, z: 1.12 }, capacityKg: 550, loadCentreM: 0.5,
      style: 'compact utility tractor, about 35 hp, four-wheel drive, open operator station with a fold-up roll bar, front loader with a pallet fork frame',
      era: '1990s to 2000s: square hood with the grille and lamps in its nose, open station, loader on bolt-on side towers' },
    wvForklift: { label: 'A counterbalance warehouse forklift, parked, forks down', L: 3.4, W: 1.07, H: 2.1, roof: 2.1, nFront: -2.28, nRear: 1.12,
      axles: [{ axle: 'front', n: -0.685, R: 0.267, tw: 0.178, half: 0.525, steers: false, drives: true, arch: { r: 1.15, crown: 1.55 } },
        { axle: 'rear', n: 0.685, R: 0.203, tw: 0.152, half: 0.452, steers: true, drives: false, arch: { r: 1.2, crown: 1.5 } }],
      mast: { kind: 'two-stage mast (outer and inner uprights), carriage with a load backrest', lowered: 0.045, raised: 3.3, mastLowered: 2.0, mastExtended: 4.45 },
      forks: { heelN: -1.21, blade: 1.07, width: 0.1, thick: 0.045, shankH: 0.52, centres: 0.58 }, seat: { n: 0.34, z: 1.08 }, capacityKg: 2500, loadCentreM: 0.5,
      style: 'counterbalance forklift, 2,500 kg (5,000 lb) at 500 mm, cushion tyres, two-stage mast, overhead guard, LPG cylinder',
      era: '1990s to 2000s: square counterweight with the LPG cylinder across it, slatted overhead guard, open mast' },
  };
  /* the pallet: 40 in (1.016 m) across e, 48 in (1.219 m) along n; stringers along n at their centres e; boards across e at [n0, n1] */
  const PALLET = (() => { const Lp = 1.219, Wp = 1.016, t = 0.019, sw = 0.038, sh = 0.089, end = 0.14, mid = 0.089, half = Lp / 2;
    const top = [[-half, -half + end]], inner = 5, span = Lp - 2 * end, gap = (span - inner * mid) / (inner + 1);
    for (let i = 0; i < inner; i++) { const a = -half + end + gap * (i + 1) + mid * i; top.push([a, a + mid]); } top.push([half - end, half]);
    // bottom: the two lead boards at the ends and three in the middle, so a fork through a notch passes between them: the two off the
    // middle stop where the notches start
    const notch = { len: 0.229, depth: 0.038, centres: [-0.292, 0.292] }, nIn = notch.centres[1] - notch.len / 2;
    const bottom = [[-half, -half + end], [-nIn, -nIn + mid], [-mid / 2, mid / 2], [nIn - mid, nIn], [half - end, half]];
    return { label: 'A standard 48 x 40 in stringer pallet', L: Lp, W: Wp, H: 2 * t + sh, board: t, stringer: { w: sw, h: sh, e: [-(Wp / 2 - sw / 2), 0, Wp / 2 - sw / 2] },
      top, bottom, notch, weightKg: 20, ratedKg: 1000,
      style: 'standard 48 x 40 in (1219 x 1016 mm) stringer pallet, partial four-way entry', era: 'any: the common North American grocery pallet' }; })();

  // ---- helpers --------------------------------------------------------------------------------------------------------------------------
  const wheel = (C, a, s, hubMat, hubR, k) => { const e0 = s > 0 ? a.half - a.tw : -a.half, e1 = s > 0 ? a.half : -a.half + a.tw;
    hcyl(C, e0, e1, a.n, a.R, a.R, k || 14, 'ssTyre', { tag: 'wheel', hub: hubMat, outer: s, hubR }); };
  /* the two body sides from na to nb at |e| = hw, top z top, bottom the sill or an arch over each listed axle (a.arch, else ARCH: in tyre
     radii, the arch's radius and the height of its crown) */
  function sides(C, hw, na, nb, top, sill, axles, mat, tag) { const N = Math.max(2, Math.ceil((nb - na) / 0.05));
    const bot = (n) => { let z = sill; for (const a of axles) { const A = a.arch || ARCH, ra = a.R * A.r, zc = a.R * A.crown - ra, d = Math.abs(n - a.n); if (d < ra) z = Math.max(z, zc + Math.sqrt(ra * ra - d * d)); } return Math.min(z, top - 0.02); };
    for (let i = 0; i < N; i++) { const a = na + (nb - na) * i / N, b = na + (nb - na) * (i + 1) / N;
      for (const s of [-1, 1]) F(C, [[s * hw, a, bot(a)], [s * hw, b, bot(b)], [s * hw, b, top], [s * hw, a, top]], mat, { tag }); } }
  /* a fender over axle a's wheel on side s: a shell of radius r (t thick) arched from where it meets height zb in front of the wheel to
     where it meets it behind, across e0..e1, and a valance on its outer face filling the arch down to zb (the tyre shows below zb);
     inner: the same panel on its inner face (a wall between the tyre and the seat) */
  function fender(C, a, r, t, zb, e0, e1, s, mat, inner) { const ro = r + t, a0 = Math.asin(Math.max(-1, Math.min(1, (zb - a.R) / ro))), A = [a0, Math.PI - a0], K = 12;
    const at = (q, rr) => [a.n + Math.cos(q) * rr, a.R + Math.sin(q) * rr], eo = s > 0 ? e1 : e0;
    for (let i = 0; i < K; i++) { const qa = A[0] + (A[1] - A[0]) * i / K, qb = A[0] + (A[1] - A[0]) * (i + 1) / K, pa = at(qa, ro), pb = at(qb, ro), ia = at(qa, r), ib = at(qb, r);
      F(C, [[e0, pa[0], pa[1]], [e1, pa[0], pa[1]], [e1, pb[0], pb[1]], [e0, pb[0], pb[1]]], mat, { tag: 'fender' });
      const ei = s > 0 ? e0 : e1; F(C, s > 0 ? [[ei, ia[0], ia[1]], [ei, pa[0], pa[1]], [ei, pb[0], pb[1]], [ei, ib[0], ib[1]]] : [[ei, ib[0], ib[1]], [ei, pb[0], pb[1]], [ei, pa[0], pa[1]], [ei, ia[0], ia[1]]], mat, { tag: 'fender' });
      const v = [[eo, pa[0], zb], [eo, pb[0], zb], [eo, pb[0], pb[1]], [eo, pa[0], pa[1]]]; F(C, s > 0 ? v.reverse() : v, mat, { tag: 'fender' });
      if (inner) { const w = [[ei, pa[0], zb], [ei, pb[0], zb], [ei, pb[0], pb[1]], [ei, pa[0], pa[1]]]; F(C, s > 0 ? w : w.reverse(), mat, { tag: 'fender' }); } } }
  /* two forks: shank and blade, the heel at heelN, the blade on the ground (its top at thick) */
  function forks(C, f) { for (const s of [-1, 1]) { const c = s * f.centres / 2, e0 = c - f.width / 2, e1 = c + f.width / 2;
    box(C, e0, e1, f.heelN, f.heelN + 0.06, f.thick, f.shankH, 'wvSteel', { tag: 'fork.shank' });
    box(C, e0, e1, f.heelN - f.blade, f.heelN + 0.06, 0, f.thick, 'wvSteel', { tag: 'fork.blade' }); } }

  // ---- the tractor ------------------------------------------------------------------------------------------------------------------------
  B.wvTractor = function (C) { const T = WORK.wvTractor, p = C.s.o.paint || 'wvOrange', [fa, ra] = T.axles;
    for (const s of [-1, 1]) { wheel(C, fa, s, 'wvRim', 0.55, 14); wheel(C, ra, s, 'wvRim', 0.6, 18); }
    box(C, -0.24, 0.24, -1.42, 1.02, 0.36, 0.72, 'ssTrim', { tag: 'frame' });                         // the frame and the engine's sump
    box(C, -0.5, 0.5, fa.n - 0.05, fa.n + 0.05, 0.28, 0.38, 'ssTrim', { tag: 'axle.front' });
    box(C, -0.3, 0.3, -1.52, -1.4, 0.4, 0.8, 'ssTrim', { tag: 'weights' });                           // the front weight bracket
    // the hood: its top falls 10 cm to the nose; the grille and two lamps in its nose
    const h0 = -1.42, h1 = -0.28, zt0 = 1.18, zt1 = 1.28, hw = 0.3;
    F(C, [[-hw, h0, zt0], [hw, h0, zt0], [hw, h1, zt1], [-hw, h1, zt1]], p, { tag: 'hood.top' });
    for (const s of [-1, 1]) F(C, [[s * hw, h0, 0.72], [s * hw, h1, 0.72], [s * hw, h1, zt1], [s * hw, h0, zt0]], p, { tag: 'hood.side' });
    F(C, [[-hw, h0, 0.72], [hw, h0, 0.72], [hw, h0, zt0], [-hw, h0, zt0]], p, { tag: 'hood.nose' });
    box(C, -0.21, 0.21, h0 - 0.012, h0 + 0.004, 0.78, 1.0, 'ssTrim', { tag: 'grille' });
    for (const s of [-1, 1]) box(C, s * 0.15 - 0.07, s * 0.15 + 0.07, h0 - 0.014, h0 + 0.004, 1.04, 1.12, 'ssLamp', { tag: 'lamp.head' });
    // the dash and the steering wheel; the platform; the housing under the seat
    box(C, -0.26, 0.26, -0.28, -0.05, 0.72, 1.42, p, { tag: 'dash' });
    stick(C, [0, -0.12, 1.4], [0, 0.06, 1.58], 0.07, 'ssTrim', { tag: 'steer.column' });
    box(C, -0.19, 0.19, 0.0, 0.3, 1.57, 1.63, 'wvSeat', { tag: 'steer.wheel' });
    box(C, -0.46, 0.46, -0.05, 0.62, 0.52, 0.58, 'ssTrim', { tag: 'platform' });
    box(C, -0.3, 0.3, 0.6, 1.05, 0.4, 0.98, 'ssTrim', { tag: 'housing' });
    // the rear fenders: a shell arched over each big wheel, its outer valance down over the top third of the tyre (the owner's rule:
    // wheels partly hidden by the body), the same panel inside it by the seat; small front mudguards over the top quarter of the front tyres
    for (const s of [-1, 1]) { const ei = s * (ra.half - ra.tw - 0.04), eo = s * (ra.half + 0.03);
      fender(C, ra, ra.R + 0.07, 0.04, 2 * ra.R * 2 / 3, Math.min(ei, eo), Math.max(ei, eo), s, p, true);
      const fi = s * (fa.half - fa.tw - 0.02), fo = s * (fa.half + 0.02);
      fender(C, fa, fa.R + 0.05, 0.03, 2 * fa.R * 0.76, Math.min(fi, fo), Math.max(fi, fo), s, p); }
    box(C, -0.15, 0.15, 0.55, 0.85, 0.98, 1.0, 'ssTrim', { tag: 'seat.post' });
    box(C, -0.23, 0.23, 0.48, 0.92, 1.0, T.seat.z, 'wvSeat', { tag: 'seat' });
    box(C, -0.23, 0.23, 0.88, 0.98, T.seat.z, 1.52, 'wvSeat', { tag: 'seat.back' });
    // the roll bar, up: two posts on the fenders and a top bar
    for (const s of [-1, 1]) box(C, s * 0.59 - 0.04, s * 0.59 + 0.04, 1.06, 1.14, 1.1, T.H, 'ssTrim', { tag: 'rops' });
    box(C, -0.63, 0.63, 1.06, 1.14, T.H - 0.08, T.H, 'ssTrim', { tag: 'rops' });
    // the three-point hitch's lower links and the drawbar; the top link
    for (const s of [-1, 1]) box(C, s * 0.33 - 0.035, s * 0.33 + 0.035, 1.02, 1.52, 0.3, 0.38, 'ssTrim', { tag: 'hitch' });
    box(C, -0.05, 0.05, 1.02, T.nRear, 0.4, 0.48, 'ssTrim', { tag: 'drawbar' });
    stick(C, [0, 1.05, 0.95], [0, 1.45, 0.86], 0.07, 'ssTrim', { tag: 'hitch.top' });
    // the loader: a tower each side, the arms down to the fork frame, a cross tube, the lift rams
    for (const s of [-1, 1]) { const e0 = s > 0 ? 0.42 : -0.5, e1 = e0 + 0.08;
      box(C, e0, e1, -0.22, 0.02, 0.45, 1.62, p, { tag: 'loader.tower' });
      beam(C, e0, e1, [-0.1, 1.55], [-1.4, 0.78], 0.12, p, { tag: 'loader.arm' });
      beam(C, e0, e1, [-1.4, 0.78], [-1.68, 0.36], 0.12, p, { tag: 'loader.arm' });
      stick(C, [s * 0.38, -0.12, 0.72], [s * 0.38, -0.92, 1.06], 0.07, 'ssTrim', { tag: 'loader.ram' }); }
    box(C, -0.42, 0.42, -1.44, -1.36, 0.74, 0.84, p, { tag: 'loader.cross' });
    // the pallet fork frame: two uprights and three bars, then the forks
    const fz = -1.74; for (const s of [-1, 1]) box(C, s * 0.52 - 0.04, s * 0.52 + 0.04, fz, fz + 0.08, 0.1, 1.0, 'ssTrim', { tag: 'fork.frame' });
    for (const [z0, z1] of [[0.12, 0.24], [0.52, 0.6], [0.92, 1.0]]) box(C, -0.56, 0.56, fz, fz + 0.08, z0, z1, 'ssTrim', { tag: 'fork.frame' });
    forks(C, T.forks);
    C.dims = { w: T.W, d: T.L, h: T.H, floor: 0 }; };

  // ---- the forklift -----------------------------------------------------------------------------------------------------------------------
  B.wvForklift = function (C) { const T = WORK.wvForklift, p = C.s.o.paint || 'wvYellow', [fa, ra] = T.axles, hw = T.W / 2;
    for (const s of [-1, 1]) { wheel(C, fa, s, 'ssGalv', 0.72, 14); wheel(C, ra, s, 'ssGalv', 0.7, 12); }
    // the lower body round the wheels (arches over both axles), the floor plate, the cowl, the seat deck, the counterweight
    sides(C, hw, -0.92, T.nRear, 0.58, 0.1, T.axles, p, 'body.side');
    flat(C, -hw, hw, -0.92, -0.15, 0.58, 'ssTrim', { tag: 'floor' }); flat(C, -hw, hw, -0.15, T.nRear, 0.58, p, { tag: 'deck' });
    box(C, -hw, hw, -0.94, -0.92, 0.1, 0.58, p, { tag: 'body.front' });
    box(C, -0.5, 0.5, -0.92, -0.7, 0.58, 1.15, p, { tag: 'cowl' });
    stick(C, [0, -0.72, 1.1], [0, -0.56, 1.33], 0.06, 'ssTrim', { tag: 'steer.column' });
    box(C, -0.17, 0.17, -0.62, -0.4, 1.32, 1.38, 'wvSeat', { tag: 'steer.wheel' });
    box(C, -0.5, 0.5, -0.15, 0.78, 0.58, 0.98, p, { tag: 'hood' });
    box(C, -0.24, 0.24, -0.05, 0.38, 0.98, T.seat.z, 'wvSeat', { tag: 'seat' });
    box(C, -0.24, 0.24, 0.34, 0.44, T.seat.z, 1.5, 'wvSeat', { tag: 'seat.back' });
    box(C, -hw, hw, 0.78, T.nRear, 0.58, 1.05, p, { tag: 'counterweight' });
    F(C, [[-hw, T.nRear, 0.1], [hw, T.nRear, 0.1], [hw, T.nRear, 0.58], [-hw, T.nRear, 0.58]], p, { tag: 'body.back' });
    for (const s of [-1, 1]) box(C, s * 0.4 - 0.06, s * 0.4 + 0.06, T.nRear - 0.005, T.nRear + 0.012, 0.86, 0.96, 'ssTail', { tag: 'lamp.tail' });
    hcyl(C, -0.38, 0.38, 0.95, 1.21, 0.15, 12, 'ssGalv', { tag: 'lpg' });                                 // the LPG cylinder across the counterweight
    // the overhead guard: raked front posts from the cowl, rear posts from the hood, a framed top of four slats
    for (const s of [-1, 1]) { stick(C, [s * 0.465, -0.8, 1.12], [s * 0.465, -0.705, 2.05], 0.07, 'ssTrim', { tag: 'guard.post' });
      box(C, s * 0.465 - 0.035, s * 0.465 + 0.035, 0.7, 0.77, 0.98, 2.05, 'ssTrim', { tag: 'guard.post' });
      box(C, s * 0.465 - 0.035, s * 0.465 + 0.035, -0.74, 0.77, 2.03, T.H, 'ssTrim', { tag: 'guard.top' }); }
    for (const [n0, n1] of [[-0.74, -0.67], [0.7, 0.77]]) box(C, -0.5, 0.5, n0, n1, 2.03, T.H, 'ssTrim', { tag: 'guard.top' });
    for (const e of [-0.24, 0, 0.24]) box(C, e - 0.035, e + 0.035, -0.67, 0.7, 2.04, 2.09, 'ssTrim', { tag: 'guard.slat' });
    // the mast: outer and inner uprights, its cross members, the lift ram behind the carriage
    for (const s of [-1, 1]) { box(C, s * 0.38 - 0.05, s * 0.38 + 0.05, -1.06, -0.96, 0.06, T.mast.mastLowered, 'ssTrim', { tag: 'mast.outer' });
      box(C, s * 0.29 - 0.04, s * 0.29 + 0.04, -1.1, -1.04, 0.1, T.mast.mastLowered - 0.02, 'wvSteel', { tag: 'mast.inner' }); }
    for (const [z0, z1] of [[0.12, 0.22], [T.mast.mastLowered - 0.1, T.mast.mastLowered]]) box(C, -0.43, 0.43, -1.06, -0.96, z0, z1, 'ssTrim', { tag: 'mast.cross' });
    box(C, -0.05, 0.05, -1.02, -0.96, 0.25, 1.85, 'ssChrome', { tag: 'mast.ram' });
    // the carriage: two bars and the load backrest above them, then the forks
    for (const [z0, z1] of [[0.1, 0.22], [0.38, 0.5]]) box(C, -0.5, 0.5, -1.16, -1.1, z0, z1, 'ssTrim', { tag: 'carriage' });
    for (const e of [-0.47, -0.235, 0, 0.235, 0.47]) box(C, e - 0.03, e + 0.03, -1.15, -1.11, 0.5, 1.22, 'ssTrim', { tag: 'backrest' });
    box(C, -0.5, 0.5, -1.15, -1.11, 1.16, 1.22, 'ssTrim', { tag: 'backrest' });
    forks(C, T.forks);
    C.dims = { w: T.W, d: T.L, h: T.H, floor: 0 }; };

  // ---- the pallet -------------------------------------------------------------------------------------------------------------------------
  B.wvPallet = function (C) { const P = PALLET, w = C.s.o.paint || 'ssPine', t = P.board, sw = P.stringer.w, sh = P.stringer.h, hw = P.W / 2, half = P.L / 2;
    for (const [n0, n1] of P.bottom) box(C, -hw, hw, n0, n1, 0, t, w, { tag: 'deck.bottom' });
    // each stringer: solid, with its two notches cut up from its foot
    const cuts = P.notch.centres.map(c => [c - P.notch.len / 2, c + P.notch.len / 2]);
    for (const e of P.stringer.e) { let n = -half;
      for (const [c0, c1] of cuts) { box(C, e - sw / 2, e + sw / 2, n, c0, t, t + sh, w, { tag: 'stringer' }); box(C, e - sw / 2, e + sw / 2, c0, c1, t + P.notch.depth, t + sh, w, { tag: 'stringer' }); n = c1; }
      box(C, e - sw / 2, e + sw / 2, n, half, t, t + sh, w, { tag: 'stringer' }); }
    for (const [n0, n1] of P.top) box(C, -hw, hw, n0, n1, t + sh, P.H, w, { tag: 'deck.top' });
    C.dims = { w: P.W, d: P.L, h: P.H, floor: 0 }; };

  K.wvTractor = { label: WORK.wvTractor.label, foot: [-WORK.wvTractor.W / 2, WORK.wvTractor.W / 2, WORK.wvTractor.nFront, WORK.wvTractor.nRear] };
  K.wvForklift = { label: WORK.wvForklift.label, foot: [-WORK.wvForklift.W / 2, WORK.wvForklift.W / 2, WORK.wvForklift.nFront, WORK.wvForklift.nRear] };
  K.wvPallet = { label: PALLET.label, foot: [-PALLET.W / 2, PALLET.W / 2, -PALLET.L / 2, PALLET.L / 2] };
  root.NmcWorkVehicles.WORK = WORK; root.NmcWorkVehicles.PALLET = PALLET;
})(typeof globalThis !== 'undefined' ? globalThis : this);
