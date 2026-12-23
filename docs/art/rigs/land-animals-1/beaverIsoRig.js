/* Hidden Harbours: BEAVER (Castor canadensis).  1.0 m with its tail.
   What it is known by: a low brown loaf with a broad flat dark tail; in the water a head, a strip of back and a wake. */
(function (root) {
  const Q = root.Quadruped;
  const MATS = {
    coat: ['#33231a', '#483224', '#624532', '#7c5a42', '#957156', '#bf9d7f'],
    belly: ['#4a382a', '#614b39', '#7c624c', '#947a61', '#aa9077'],
    tail: ['#1b1a1b', '#262425', '#333031', '#423e3e', '#534e4c'],
    paw: ['#191616', '#231f1e', '#2f2928', '#3b3432', '#48403d'],
    dark: ['#151110', '#1c1716', '#241e1c', '#2d2623', '#362e2b'],
    wood: ['#4a3c2f', '#655442', '#85705a', '#a08a70', '#b9a388'],
    pale: ['#947a4e', '#b39764', '#d0b57e', '#e0ca99', '#ecdcb4'],
    leaf: ['#2c4426', '#3c5b31', '#50753e', '#698f4f', '#86a965'],
  };
  const BODY = { label: 'Beaver', length_m: 1.0, total_m: 1.0, height_m: 0.32, side_px: [32, 32], mass_kg: 20, width_m: 0.30,
    sh: [0.150, 0.150], hip: [-0.140, 0.185], chest: 0.122, waist: 0.150, haunch: 0.158, wide: 1.02, arch: 0.020, breast: [0.03, 0.095], rump: [0.05, 0.100],
    neckAt: [0.05, 0.010], neck: 0.080, neckR: [0.108, 0.088], headR: 0.084, headW: 1.02, skull: [0.55, 0.86], muz: [0.125, 0.054, 0.040, 0.16], nose: 0.024,
    ear: { at: [0.058, -0.016, 0.054], len: 0.026, r: [0.022, 0.019], out: 0.4, back: 0.2, thin: 0.7 }, eye: [0.064, 0.052, 0.030, 0.9, 0.45],
    rest: { F: [0.080, 0.190], H: [0.120, -0.120] },
    fore: { at: [0.02, 0.070, -0.040], up: 0.075, lo: 0.080, r: [0.044, 0.034, 0.026], pawR: 0.024, paw: 0.032 },
    hind: { at: [0.00, 0.080, -0.060], up: 0.090, lo: 0.080, meta: 0.060, hockA: 0.40, hockK: 0, r: [0.080, 0.052, 0.034, 0.030], pawR: 0.027, paw: 0.070 },
    tail: { at: [0.08, -0.080], len: 0.31, r: [0.050, 0.068, 0.086, 0.088, 0.060], flat: 0.22, el: [-0.55, 0.0] } };
  const matOf = { trunk: (h) => h.n[2] < -0.5 ? 'belly' : 'coat', neck: 'coat', head: (h) => 'coat', muzzle: (h) => h.y > 0.095 && h.z < -0.02 ? 'belly' : 'coat', ear: () => 'dark',
    fore: (k) => k < 1 ? 'coat' : 'paw', hind: (k) => k < 2 ? 'coat' : 'paw', tail: (t) => t < 0.10 ? 'coat' : 'tail' };
  const D = { EDGE: { foot: 0.09, rows: 6, least: 5, second: 4, skip: ['dark', 'tail', 'paw', 'wood', 'pale', 'leaf', 'foam'] }, W: 64, H: 64, pivot: [32, 46], BODY, MATS, matOf, EYE: '#0f0c0b' };
  // ---- states ------------------------------------------------------------------------------------------------------
  D.ANIMS = { stand: { n: 2, ms: 700 }, walk: { n: 8, ms: 110 }, run: { n: 6, ms: 80 }, alert: { n: 2, ms: 560 }, sitdown: { n: 2, ms: 160 }, sit: { n: 2, ms: 760 }, liedown: { n: 2, ms: 180 }, sleep: { n: 2, ms: 1200 }, feed: { n: 4, ms: 180 }, gnaw: { n: 4, ms: 130 }, drag: { n: 8, ms: 130 },
    swim: { n: 6, ms: 130 }, haul: { n: 6, ms: 150 }, float: { n: 2, ms: 640 }, surface: { n: 4, ms: 140 }, dive: { n: 5, ms: 120 }, slap: { n: 6, ms: 90 } };
  D.AORDER = ['stand', 'walk', 'run', 'alert', 'sitdown', 'sit', 'liedown', 'sleep', 'feed', 'gnaw', 'drag', 'swim', 'haul', 'float', 'surface', 'dive', 'slap'];
  const MO = 'dragging a branch to the lodge';
  D.MOTION = {
    stand: { v: 0, loop: true, camera: 'Resting' }, walk: { v: 0.42, loop: true, camera: 'Resting', note: 'the waddle' }, run: { v: 3.20, loop: true, camera: 'Sliding', note: 'the scramble to the water: slower than a sprint, so it never feeds far from it' }, alert: { v: 0, loop: true, camera: 'Alert' },
    sitdown: { v: 0, loop: false, next: 'sit', reverse: 'stand', camera: 'Resting' }, sit: { v: 0, loop: true, camera: 'Resting' }, liedown: { v: 0, loop: false, next: 'sleep', reverse: 'stand', camera: 'Resting' }, sleep: { v: 0, loop: true, camera: 'Resting' },
    feed: { v: 0, loop: true, camera: 'Resting', note: 'sits up and turns a twig in its hands' }, gnaw: { v: 0, loop: true, camera: 'Resting', note: 'at a stem or a stump' },
    drag: { v: 0.35, backward: true, loop: true, camera: 'Resting', moment: MO, part: 'act', note: 'walks backwards: it moves tail first, against its heading' },
    swim: { v: 0.80, loop: true, water: true, camera: 'Swimming', note: 'a head, a strip of back and a wake' }, haul: { v: 0.55, loop: true, water: true, camera: 'Swimming', moment: MO, part: 'swim', note: 'the branch across its mouth' },
    float: { v: 0, loop: true, water: true, camera: 'Swimming' }, surface: { v: 0, loop: false, water: true, next: 'float', camera: 'Swimming' }, dive: { v: 0, loop: false, water: true, next: 'under', camera: 'Diving', note: 'then it is not drawn' }, slap: { v: 0, loop: false, water: true, next: 'under', camera: 'Diving', note: 'the alarm: the tail comes down flat, a splash, and it is gone. The host plays it when it is frightened in the water' },
  };
  D.TRANSITIONS = [['stand', 'walk'], ['walk', 'stand'], ['walk', 'run'], ['run', 'walk'], ['alert', 'run'], ['stand', 'alert'], ['alert', 'stand'], ['walk', 'alert'], ['gnaw', 'alert'], ['drag', 'alert'], ['drag', 'run'], ['stand', 'sitdown'], ['sitdown', 'sit'], ['sit', 'stand'], ['sit', 'feed'], ['feed', 'sit'], ['stand', 'liedown'], ['liedown', 'sleep'], ['sleep', 'stand'], ['stand', 'gnaw'], ['gnaw', 'stand'], ['gnaw', 'drag'], ['stand', 'drag'], ['drag', 'stand'], ['drag', 'haul'], ['walk', 'swim'], ['swim', 'walk'], ['run', 'dive'], ['run', 'swim'], ['swim', 'float'], ['float', 'swim'], ['swim', 'dive'], ['haul', 'dive'], ['haul', 'float'], ['float', 'dive'], ['swim', 'slap'], ['float', 'slap'], ['haul', 'slap'], ['dive', 'under'], ['slap', 'under'], ['under', 'surface'], ['surface', 'float'], ['surface', 'swim']];
  D.MOMENTS = { [MO]: { states: ['drag', 'haul'], hours: [[18, 5]], hold_min_s: 0 } };
  const A = root.AnimalPainter, C = Q.cycle, sin = Math.sin, cos = Math.cos, o = Object.assign, W4 = { HL: 0, FL: 0.75, HR: 0.5, FR: 0.25 }, F4 = (a) => ({ FL: a[0], FR: a[1], HL: a[2], HR: a[3] }), ALL = { FL: 1, FR: 1, HL: 1, HR: 1 };
  const ST = F4([[-0.110, 0.235, 0], [0.110, 0.205, 0], [-0.130, -0.110, 0], [0.130, -0.140, 0]]), LAP = F4([[-0.045, 0.130, 0.150], [0.045, 0.130, 0.150], [-0.125, 0.040, 0], [0.125, 0.040, 0]]);
  const SITB = { SH: [0, 0.010, 0.285], HIP: [0, -0.070, 0.155], arch: 0.010, feet: LAP, toe: { FL: 0.5, FR: 0.5 }, neck: [0.75, 0, 0.9], tail: { el: [-0.30, 0], yaw: [0.05, 0.15] } };
  /* in the water: the back barely out, the head carried level, the tail trailing under */
  const WET = (z, y) => ({ SH: [0, 0.270 + (y || 0), -0.125 + z], HIP: [0, -0.030 + (y || 0), -0.185 + z], arch: 0.010, tuck: ALL, neck: [0.95, 0, 1.25], head: [-0.04, 0, 0], wet: true, waterZ: 0, tail: { el: [-0.10, -0.05], yaw: [0, 0] } });
  D.POSE = {
    stand: [{ feet: ST, neck: [0.42, 0, 1], head: [-0.02, 0, 0], tail: { yaw: [0.10, 0.25] } }, { feet: ST, neck: [0.48, 0.1, 1], head: [0.0, 0.4, 0], tail: { yaw: [0.0, -0.2] } }],
    walk: C(D, 8, 110, { v: 0.42, duty: 0.58, lift: 0.040, at: W4 }, (p) => ({ sh: [0.020 * sin(p), 0, 0], hip: [-0.022 * sin(p), 0, 0.006 * cos(2 * p)], neck: [0.12, 0.10 * sin(p), 1], head: [-0.10, 0, 0], tail: { yaw: [0.16 * sin(p), 0.30 * sin(p - 0.5)] } })),
    run: C(D, 6, 80, { v: 3.20, duty: 0.10, lift: 0.055, over: 0.045, at: { HL: 0, HR: 0.95, FL: 0.52, FR: 0.45 } }, (p) => ({ sh: [0, -0.020 * cos(p), 0.012 - 0.018 * cos(p)], hip: [0, 0.030 * cos(p), 0.018 + 0.022 * cos(p)], arch: 0.025 + 0.022 * cos(p), neck: [0.15, 0, 1.05], head: [0, 0, 0], tail: { el: [-0.25 + 0.25 * sin(p), 0.15 * sin(p - 0.8)], yaw: [0, 0] } })),
    alert: [{ feet: ST, sh: [0, 0, 0.030], neck: [0.60, 0, 1.15], head: [0.05, 0, 0], tail: { yaw: [0.05, 0.1] } }, { feet: ST, sh: [0, 0, 0.034], neck: [0.65, 0.15, 1.2], head: [0.05, -0.45, 0], tail: { el: [-0.45, 0.1], yaw: [0.05, 0.0] } }],
    sitdown: [{ feet: F4([[-0.085, 0.180, 0], [0.085, 0.165, 0], [-0.128, -0.060, 0], [0.128, -0.080, 0]]), SH: [0, 0.110, 0.190], HIP: [0, -0.110, 0.170], neck: [0.40, 0, 1], head: [-0.1, 0, 0], tail: { yaw: [0.1, 0.2] } }, { feet: F4([[-0.060, 0.155, 0.070], [0.060, 0.155, 0.070], [-0.126, 0.000, 0], [0.126, 0.000, 0]]), SH: [0, 0.055, 0.245], HIP: [0, -0.085, 0.160], neck: [0.60, 0, 0.95], head: [-0.15, 0, 0], tail: { el: [-0.4, 0], yaw: [0.05, 0.15] } }],
    sit: [o({ head: [-0.25, 0, 0] }, SITB), o({ head: [-0.20, 0.5, 0] }, SITB, { neck: [0.75, 0.2, 0.9], tail: { el: [-0.30, 0.05], yaw: [0.0, -0.15] } })],
    liedown: [{ sh: [0, 0.005, -0.012], hip: [0, 0.010, -0.018], neck: [0.05, 0.3, 1], head: [-0.15, 0.2, 0], tail: { yaw: [0.2, 0.4] }, tuck: { FL: 1, FR: 1 } }, { sh: [0, 0.005, -0.024], hip: [0.005, 0.010, -0.028], neck: [-0.10, 0.6, 1], head: [-0.15, 0.4, 0], tail: { yaw: [0.35, 0.7] }, tuck: ALL }],
    sleep: [{ sh: [0, 0.005, -0.030], hip: [0.010, 0.010, -0.034], bend: -0.030, neck: [-0.20, 0.8, 1], head: [-0.15, 0.5, 0], tail: { yaw: [0.5, 1.0] }, tuck: ALL, shut: true }, { sh: [0, 0.005, -0.022], hip: [0.010, 0.010, -0.022], arch: 0.032, bend: -0.030, neck: [-0.16, 0.8, 1], head: [-0.15, 0.6, 0], tail: { yaw: [0.5, 1.15] }, tuck: ALL, shut: true }],
    feed: [0, 1, 2, 3].map(i => o({}, SITB, { head: [-0.40 + 0.12 * (i & 1), [0, 0.12, 0, -0.12][i], 0], twig: [0.30, -0.1, -0.35, 0.1][i], feet: F4([[-0.045, 0.135, 0.165 + 0.02 * (i & 1)], [0.045, 0.135, 0.185 - 0.02 * (i & 1)], [-0.125, 0.040, 0], [0.125, 0.040, 0]]), tail: { el: [-0.3, 0], yaw: [0.05, 0.10 + 0.08 * i] } })),
    gnaw: [0, 1, 2, 3].map(i => ({ SH: [0, 0.110, 0.225], HIP: [0, -0.110, 0.165], arch: 0.015, feet: F4([[-0.075, 0.260, 0.130], [0.075, 0.260, 0.110], [-0.128, -0.050, 0], [0.128, -0.070, 0]]), neck: [0.15 + [0, 0.10, 0, -0.10][i], [0.06, 0, -0.08, 0.20][i], 1], head: [-0.25, [0.1, 0, -0.1, 0][i], [0.45, 0.10, -0.45, -0.1][i]], jaw: i & 1 ? 0.016 : 0, tail: { yaw: [0.1, 0.2 + 0.08 * i] } })),
    drag: C(D, 8, 130, { v: -0.35, duty: 0.58, lift: 0.036, at: W4, fwdF: -0.12, fwdH: -0.12 }, (p) => ({ dy: -0.12, sh: [0.018 * sin(p), 0, -0.004], hip: [-0.018 * sin(p), -0.010, 0.004 * cos(2 * p)], neck: [0.02 + 0.04 * cos(2 * p), 0.10 * sin(p), 1], head: [-0.10, 0, 0], branch: 'drag', sway: 0.10 * sin(p), tail: { el: [-0.40, 0.05], yaw: [0.12 * sin(p), 0.22 * sin(p)] } })),
    swim: [0, 1, 2, 3, 4, 5].map(i => { const p = i / 6 * 2 * Math.PI; return o(WET(0.008 * sin(p)), { wake: i / 6, neck: [0.95, 0.05 * sin(p), 1.25], tail: { el: [-0.08, -0.02 + 0.1 * sin(p)], yaw: [0.15 * sin(p), 0.35 * sin(p)] } }); }),
    haul: [0, 1, 2, 3, 4, 5].map(i => { const p = i / 6 * 2 * Math.PI; return o(WET(0.012 + 0.008 * sin(p)), { wake: i / 6, branch: 'swim', sway: 0.10 * sin(p + 0.4), neck: [1.0, 0.05 * cos(p), 1.3], tail: { el: [-0.08, -0.02 + 0.1 * sin(p)], yaw: [0.15 * sin(p), 0.35 * sin(p)] } }); }),
    float: [o(WET(0.012), { ring: 0.2 }), o(WET(0.022), { ring: 0.7, neck: [1.0, 0.15, 1.3], head: [0, 0.45, 0] })],
    surface: [o(WET(-0.150), { ring: 0.0, neck: [1.15, 0, 1.3], head: [0.35, 0, 0] }), o(WET(-0.085), { ring: 0.35, neck: [1.10, 0, 1.3], head: [0.20, 0, 0] }), o(WET(-0.030), { ring: 0.65, neck: [1.0, 0, 1.3], head: [0.08, 0, 0] }), o(WET(0.008), { ring: 0.95 })],
    dive: [o(WET(0.020), { ring: 0.1, neck: [0.20, 0, 1], head: [-0.45, 0, 0] }), { SH: [0, 0.260, -0.110], HIP: [0, 0.000, 0.000], arch: 0.040, tuck: ALL, wet: true, waterZ: 0, ring: 0.3, neck: [-0.50, 0, 1], head: [-0.9, 0, 0], tail: { el: [0.10, -0.2], yaw: [0, 0] } }, { SH: [0, 0.210, -0.230], HIP: [0, 0.030, -0.040], arch: 0.030, tuck: ALL, wet: true, waterZ: 0, ring: 0.55, neck: [-1.0, 0, 1], head: [-1.2, 0, 0], tail: { el: [0.70, 0.25], yaw: [0, 0] } }, { SH: [0, 0.110, -0.340], HIP: [0, 0.010, -0.170], arch: 0.0, tuck: ALL, wet: true, waterZ: 0, ring: 0.8, neck: [-1.1, 0, 1], head: [-1.2, 0, 0], tail: { el: [1.15, 0.90], yaw: [0, 0] } }, { SH: [0, 0.100, -0.520], HIP: [0, 0.020, -0.370], arch: 0.0, tuck: ALL, wet: true, waterZ: 0, ring: 1.0, neck: [-1.1, 0, 1], head: [-1.2, 0, 0], tail: { el: [1.25, 1.25], yaw: [0, 0] } }],
    slap: [o(WET(0.010), { ring: 0.1, tail: { el: [0.65, 0.95], yaw: [0, 0] } }), o(WET(0.000), { ring: 0.2, tail: { el: [1.05, 1.35], yaw: [0, 0] } }), o(WET(-0.010), { ring: 0.4, neck: [0.2, 0, 1], tail: { el: [0.20, 0.05], yaw: [0, 0] } }), o(WET(-0.040), { splash: 1, neck: [0, 0, 1], head: [-0.4, 0, 0], tail: { el: [0.02, -0.05], yaw: [0, 0] } }), o(WET(-0.130), { splash: 2, neck: [-0.4, 0, 1], head: [-0.8, 0, 0], tail: { el: [0.1, 0], yaw: [0, 0] } }), o(WET(-0.330), { splash: 3, neck: [-0.8, 0, 1], head: [-1, 0, 0], tail: { el: [0.2, 0], yaw: [0, 0] } })],
  };
  MATS.foam = ['#6f949b', '#83a7ac', '#96b8bb', '#adc9ca', '#d8e8e7'];
  D.extra = (q, p) => {
    const c = A.cone, add = Q.add, Z = [0, 0, 1];
    /* on the water: short bent pieces with gaps between them, never a line.  bit() follows a curve from t0 to t1 in three small steps, thinner at both ends */
    const bit = (curve, t0, t1, r, st) => { const P0 = [0, 1, 2, 3].map(k => curve(t0 + (t1 - t0) * k / 3)), w = [0.75, 1, 1, 0.75]; for (let k = 0; k < 3; k++) q.Q.push(c([P0[k][0], P0[k][1], 0.004], [P0[k + 1][0], P0[k + 1][1], 0.004], r * w[k], r * w[k + 1], 'foam', { squash: [Z, 0.12], thin: 1, fix: st })); };
    /* the wake: each piece is born at the cheek, slides back and outward, bends away and is gone before the tail ends.  Six frames move every piece to the place of the next */
    if (p.wake != null) for (const s of [-1, 1]) { const V = (t) => [s * (0.170 + 0.25 * Math.pow(Math.max(0, t), 1.7)), 0.34 - 0.70 * t]; for (let k = 0; k < 3; k++) { const t = (k + p.wake + (s > 0 ? 0 : 0.45)) % 3 / 3, l = 0.165; if (t > 0.86) continue; bit((u) => { const v = V(u); return [v[0] + s * 0.035 * sin((u - t) / l * Math.PI), v[1]]; }, t, t + l, 0.029 - 0.004 * t, t < 0.45 ? 3 : 2); } }
    /* a ring that is never closed: four short bows, none across its back, that open and thin out as it grows */
    if (p.ring != null) { const r = 0.24 + 0.15 * p.ring, E = (n) => (a) => [cos(a) * r * (1 + 0.05 * n), 0.20 + sin(a) * r * (1 - 0.04 * n)], thin = 1 - 0.35 * p.ring; for (const [n, a, l] of [[0, 0.20, 0.72], [1, 2.05, 0.64], [-1, 3.45, 0.62], [0, 5.35, 0.55]]) bit(E(n), a + 0.3 * p.ring, a + 0.3 * p.ring + l * thin, 0.024, p.ring < 0.5 ? 3 : 2); }
    if (p.splash) { const k = p.splash; for (let i = 0; i < 7; i++) { const a = i / 7 * 2 * Math.PI, r = 0.10 + 0.08 * k; q.Q.push(c([cos(a) * r * 0.7, -0.30 + sin(a) * r * 0.7, 0], [cos(a) * r, -0.30 + sin(a) * r, [0, 0.16, 0.24, 0.10][k] * (i % 2 ? 1 : 0.7)], 0.030, 0.016, 'foam', { thin: 1, fix: 4 })); } }
    if (p.twig != null) { const m = add(q.A.mouth, [0, 0.022, -0.012]), a = p.twig; q.Q.push(c(add(m, [-0.13 * cos(a), 0, -0.13 * sin(a)]), add(m, [0.13 * cos(a), 0, 0.13 * sin(a)]), 0.015, 0.013, 'pale', { thin: 1, db: 0.02 })); }
    if (p.branch) { const m = q.A.mouth, drag = p.branch === 'drag', a = drag ? 0.72 + (p.sway || 0) : Math.PI / 2 + (p.sway || 0), d = [Math.sin(a), Math.cos(a), 0], L0 = drag ? -0.13 : -0.36, L1 = drag ? 0.47 : 0.40, at = (t, z) => [m[0] + d[0] * t, m[1] + d[1] * t, z], zAt = (t) => drag ? Math.max(0.030, m[2] - 0.004 - 0.16 * Math.max(0, t)) : Math.max(0.028, m[2] - 0.01);
      const B = (t0, t1, r0, r1, mat) => q.Q.push(c(at(t0, zAt(t0)), at(t1, zAt(t1)), r0, r1, mat, { thin: 1, db: 0.03 })); B(L0, L0 + 0.05, 0.024, 0.024, 'pale'); B(L0 + 0.05, 0.12, 0.023, 0.020, 'wood'); B(0.12, L1 - 0.10, 0.020, 0.016, 'wood');
      const sd = [Math.cos(a), -Math.sin(a), 0]; for (const [t, s, l] of [[L1 - 0.30, 1, 0.13], [L1 - 0.20, -1, 0.13], [L1 - 0.08, 1, 0.10], [L1 - 0.04, -1, 0.09], [L1, 0, 0.0]]) { const b = at(t, zAt(t)), e = add(add(b, Q.mul(sd, s * l)), add(Q.mul(d, 0.06), [0, 0, 0.012])); q.Q.push(c(b, e, 0.030, 0.042, 'leaf', { squash: [Z, 0.6], thin: 1, db: 0.02 })); } }
  };
  root.BeaverIso = Q.animal(D);
})(globalThis);
