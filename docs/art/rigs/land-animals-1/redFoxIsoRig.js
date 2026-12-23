/* Hidden Harbours: RED FOX (Vulpes vulpes).  0.80 m nose to rump, 1.05 m with the brush, 0.38 m at the shoulder.
   Coat colours from foxRig.js.  What it is known by: the long low brush with its white tip, the black stockings. */
(function (root) {
  const Q = root.Quadruped;
  const MATS = {
    coat: ['#6f3626', '#8f4833', '#b25e3e', '#cb7750', '#dd936a', '#eeae88'],
    cream: ['#947a56', '#b39b74', '#cdb890', '#dfd0b0', '#ece0c8'],
    sock: ['#241a18', '#30241f', '#3d2f29', '#4b3b33', '#5b493f'],
    dark: ['#1e1614', '#241a18', '#2b201d', '#352825', '#40312c'],
  };
  MATS.rear = [MATS.coat[0], MATS.coat[0], MATS.coat[1], MATS.coat[2], MATS.coat[3]]; MATS.tip = MATS.cream; MATS.eye = ['#140f0e', '#140f0e', '#140f0e', '#140f0e', '#140f0e'];
  /* the silver fox: the same animal in a black coat frosted grey.  Lighter than life in the back, so that it still shows at night.
     Face and breast are dark; only the tip of the brush stays white. */
  const SILVER = {
    coat: ['#2b2e34', '#41464e', '#626872', '#8f96a0', '#bcc2c9', '#d6dbdf'], cream: ['#3a3e45', '#4f545c', '#686e77', '#828892', '#9ca2ab'], tip: ['#8d9298', '#aeb3b7', '#cdd1d3', '#e2e5e5', '#f3f4f2'],
    rear: ['#2b2e34', '#2b2e34', '#41464e', '#626872', '#8f96a0'], eye: ['#d9a13c', '#d9a13c', '#d9a13c', '#d9a13c', '#d9a13c'],
    sock: ['#17181b', '#1e2023', '#27292d', '#313439', '#3d4046'], dark: ['#121316', '#17181b', '#1e2023', '#27292d', '#313439'],
  };
  const BODY = { label: 'Red fox', length_m: 0.80, total_m: 1.05, height_m: 0.38, side_px: [26, 34], mass_kg: 5, width_m: 0.17,
    sh: [0.125, 0.330], hip: [-0.215, 0.332], chest: 0.086, waist: 0.070, haunch: 0.080, wide: 0.92, wideF: 1.22, arch: 0.002, breast: [0.045, 0.066], rump: [0.05, 0.055],
    neckAt: [0.03, 0.025], neck: 0.125, neckR: [0.066, 0.048], headR: 0.064, headW: 1.16, skull: [0.45, 0.80], muz: [0.150, 0.034, 0.018, 0.30], nose: 0.017, cheek: [0.048, 0.010, -0.024, 0.036],
    ear: { at: [0.042, -0.010, 0.036], len: 0.090, r: [0.041, 0.012], out: 0.26, back: 0.12, thin: 0.80 }, eye: [0.036, 0.054, 0.018, 0.75, 0.7],
    rest: { F: [0.080, 0.135], H: [0.088, -0.245] },
    fore: { at: [0.00, 0.060, -0.030], up: 0.150, lo: 0.182, r: [0.040, 0.028, 0.0215], pawR: 0.022, paw: 0.026 },
    hind: { at: [0.00, 0.054, -0.020], up: 0.130, lo: 0.130, meta: 0.095, hockA: 1.35, hockK: 2.2, r: [0.054, 0.034, 0.0225, 0.0205], pawR: 0.022, paw: 0.026 },
    tail: { at: [0.05, 0.030], len: 0.40, r: [0.034, 0.056, 0.070, 0.066, 0.026], el: [-0.95, 0.05] } };
  const matOf = {
    trunk: (h) => h.n[2] < -0.62 ? 'cream' : h.n[1] < -0.35 ? 'rear' : 'coat', rump: (h) => h.n[1] < -0.35 ? 'rear' : 'coat', breast: (h) => h.n[2] < 0.05 && h.n[1] > 0.2 ? 'cream' : 'coat',
    neck: (h) => h.n[2] < -0.15 && h.n[1] > 0.1 ? 'cream' : 'coat', head: (h) => h.z < -0.012 ? 'cream' : 'coat', cheek: (h) => h.z < 0.004 ? 'cream' : 'coat',
    muzzle: (h) => h.z < -0.010 || Math.abs(h.x) > 0.015 ? 'cream' : 'coat',
    ear: (e) => e.front ? (e.t > 0.72 ? 'dark' : 'cream') : (e.t > 0.18 ? 'dark' : 'coat'),
    fore: (k) => k === 0 ? 'coat' : k === 1 ? (h) => h.t > 0.12 ? 'sock' : 'coat' : 'sock', hind: (k) => k < 1 ? 'coat' : k === 1 ? (h) => h.t > 0.62 ? 'sock' : 'coat' : 'sock',
    tail: (t) => t > 0.70 ? 'tip' : t < 0.16 ? 'rear' : 'coat' };
  const D = { EDGE: { foot: 0.10, rows: 5, least: 4, skip: ['dark', 'sock', 'grass', 'eye', 'rear'] }, W: 64, H: 64, pivot: [32, 46], BODY, MATS, matOf, EYE: '#140f0e' };
  /* the head by hand from straight behind and straight before, where the solids gave an orange stick: two black ears with a gap, the head
     wider than the neck, white cheeks over a white chest, and a dark step where it stands before the body.  Every other view keeps the solids. */
  D.HEAD = { el: -0.05, up: 9, bib: { 4: 2 }, key: { D: ['dark', 1], d: ['dark', 3], O: ['coat', 4], o: ['coat', 3], q: ['coat', 2], k: ['coat', 0], C: ['cream', 4], c: ['cream', 3], b: ['cream', 2], N: ['dark', 0], e: ['eye', 0] },
    views: {
      0: ['D....D.', 'Dd..dD.', 'DdOOdD.', 'OOOOoq.', 'COOooc.', '.kook..', '..kk...'],
      4: ['D.....D.', 'DC...cD.', 'DOOOOoD.', 'OOOOOoq.', 'OeOOoeq.', 'CCCOOcb.', '.CCNNb..', '.cCCCb..', '..cCb...'],
    }, at: { 0: [3, 4], 4: [3, 4] } };
  // ---- states ------------------------------------------------------------------------------------------------------
  D.ANIMS = { stand: { n: 2, ms: 640 }, walk: { n: 8, ms: 90 }, trot: { n: 8, ms: 60 }, run: { n: 6, ms: 50 }, alert: { n: 2, ms: 520 }, sitdown: { n: 2, ms: 130 }, sit: { n: 2, ms: 700 },
    liedown: { n: 2, ms: 160 }, sleep: { n: 2, ms: 1100 }, feed: { n: 4, ms: 150 }, listen: { n: 2, ms: 560 }, pounce: { n: 14, ms: 95 } };
  D.AORDER = ['stand', 'walk', 'trot', 'run', 'alert', 'sitdown', 'sit', 'liedown', 'sleep', 'feed', 'listen', 'pounce'];
  /* camera: which of today's five poses fits (Resting 0, Alert 1, Sliding 2, Swimming 3, Diving 4) */
  D.MOTION = {
    stand: { v: 0, loop: true, camera: 'Resting' }, walk: { v: 0.70, loop: true, camera: 'Resting' }, trot: { v: 1.90, loop: true, camera: 'Resting', note: 'on its way somewhere; also walks to cover' },
    run: { v: 6.50, loop: true, camera: 'Sliding', note: 'the flight: faster than a sprinting player (5.5)' }, alert: { v: 0, loop: true, camera: 'Alert' },
    sitdown: { v: 0, loop: false, next: 'sit', reverse: 'stand', camera: 'Resting', note: 'played backwards it stands up' }, sit: { v: 0, loop: true, camera: 'Resting' },
    liedown: { v: 0, loop: false, next: 'sleep', reverse: 'sit', camera: 'Resting', note: 'played backwards it sits up' }, sleep: { v: 0, loop: true, camera: 'Resting' }, feed: { v: 0, loop: true, camera: 'Resting', note: 'berries, beetles, grass; never a catch' },
    listen: { v: 0, loop: true, hold_s: [4, 7], next: 'pounce', camera: 'Resting', moment: 'the pounce', part: 'hold' },
    pounce: { v: 0, loop: false, next: 'stand', travel: 1.20, travelFrames: [2, 7], camera: 'Resting', moment: 'the pounce', part: 'act', note: 'comes up with grass, shakes; no catch is ever drawn' },
  };
  D.TRANSITIONS = [['stand', 'walk'], ['walk', 'stand'], ['walk', 'trot'], ['trot', 'walk'], ['trot', 'stand'], ['stand', 'trot'], ['trot', 'run'], ['run', 'trot'], ['alert', 'run'], ['stand', 'alert'], ['alert', 'stand'], ['alert', 'trot'], ['walk', 'alert'], ['trot', 'alert'], ['feed', 'alert'], ['listen', 'alert'], ['sit', 'alert'], ['stand', 'sitdown'], ['sitdown', 'sit'], ['sit', 'stand'], ['sit', 'liedown'], ['liedown', 'sleep'], ['sleep', 'sit'], ['sleep', 'alert'], ['stand', 'feed'], ['feed', 'stand'], ['stand', 'listen'], ['listen', 'stand'], ['listen', 'pounce'], ['pounce', 'stand'], ['pounce', 'alert']];
  D.MOMENTS = { 'the pounce': { states: ['listen', 'pounce'], hours: [[5, 8], [18, 22]], hold_min_s: 4 } };

  const ST = { FL: [-0.076, 0.170, 0], FR: [0.076, 0.100, 0], HL: [-0.088, -0.215, 0], HR: [0.092, -0.310, 0] }, W4 = { HL: 0, FL: 0.75, HR: 0.5, FR: 0.25 }, sin = Math.sin, cos = Math.cos;
  const BRUSH = { el: [-0.75, -0.05], yaw: [0.50, 0.95] }, C = Q.cycle, air = Q.air, o = Object.assign;
  const SIT = { SH: [0, 0.075, 0.355], HIP: [0, -0.105, 0.125], arch: -0.004, feet: { FL: [-0.050, 0.145, 0], FR: [0.050, 0.125, 0], HL: [-0.100, 0.005, 0], HR: [0.100, 0.005, 0] }, hock: { HL: 0.18, HR: 0.18 }, tail: { el: [-0.40, 0.0], yaw: [0.9, 2.5] } };
  const CURL = { SH: [0.035, 0.115, 0.090], HIP: [0.030, -0.120, 0.088], bend: -0.060, arch: 0.012, tuck: { FL: 1, FR: 1, HL: 1, HR: 1 }, neck: [-0.10, 1.75, 0.95], head: [-0.22, 0.85, 0], ear: [0.35, 0.35], shut: true, tail: { el: [-0.20, 0.0], yaw: [1.0, 2.9] } };
  const LOW = { FL: [-0.076, 0.185, 0], FR: [0.076, 0.165, 0], HL: [-0.090, -0.170, 0], HR: [0.090, -0.200, 0] }, UP = (y, z) => ({ FL: [-0.100, y, z], FR: [0.100, y + 0.02, z - 0.02] }), DN = (y, z) => ({ HL: [-0.115, y, z], HR: [0.115, y - 0.02, z + 0.01] });
  D.POSE = {
    stand: [{ feet: ST, neck: [0.75, 0, 1], head: [0.0, 0, 0], tail: BRUSH }, { feet: ST, neck: [0.72, 0.1, 1], head: [0.0, 0.45, 0], tail: { el: [-0.80, 0.02], yaw: [0.40, 1.15] } }],
    walk: C(D, 8, 90, { v: 0.70, duty: 0.60, lift: 0.055, at: W4 }, (p) => ({ sh: [0, 0, -0.008 + 0.005 * cos(2 * p)], hip: [0, 0, -0.006 - 0.005 * cos(2 * p)], neck: [0.50 + 0.05 * cos(2 * p), 0, 1], head: [-0.05, 0, 0], tail: { el: [-0.72, 0.02], yaw: [0.12 * sin(p), 0.40 * sin(p - 0.7)] } })),
    trot: C(D, 8, 60, { v: 1.90, duty: 0.36, lift: 0.075, at: { HL: 0, FR: 0, HR: 0.5, FL: 0.5 } }, (p) => ({ sh: [0, 0, -0.022 + 0.014 * cos(2 * p - 0.9)], hip: [0, 0, -0.022 + 0.014 * cos(2 * p - 0.9)], neck: [0.42, 0, 1.02], head: [0.0, 0, 0], tail: { el: [-0.45, 0.06 + 0.05 * cos(2 * p)], yaw: [0.06 * sin(p), 0.22 * sin(p - 0.7)] } })),
    run: C(D, 6, 50, { v: 6.50, duty: 0.18, lift: 0.085, over: 0.10, at: { HL: 0, HR: 0.92, FL: 0.52, FR: 0.42 }, fwdH: 0.03 }, (p) => ({ sh: [0, 0.010 - 0.030 * cos(p - 0.5), -0.050 - 0.020 * cos(p - 0.3)], hip: [0, 0.010 + 0.035 * cos(p - 0.5), -0.045 + 0.022 * cos(p - 0.3)], arch: 0.004 + 0.030 * cos(p - 0.4), neck: [0.20 - 0.10 * cos(p), 0, 1.08], head: [0.04, 0, 0], ear: [0.55, 0.55], tail: { el: [-0.12 + 0.16 * sin(p), 0.05 + 0.14 * sin(p - 0.9)], yaw: [0, 0] } })),
    alert: [{ feet: ST, sh: [0, 0.005, 0.010], neck: [1.05, 0, 1.10], head: [0.0, 0, 0], tail: { el: [-0.60, 0.05], yaw: [0.35, 0.60] } }, { feet: ST, sh: [0, 0.005, 0.012], neck: [1.10, 0, 1.12], head: [0.04, -0.22, 0], earYaw: [0, 0.9], ear: [0, 0.10], tail: { el: [-0.50, 0.15], yaw: [0.30, 0.50] } }],
    sitdown: [{ SH: [0, 0.110, 0.335], HIP: [0, -0.170, 0.255], feet: o({}, ST, { HL: [-0.092, -0.120, 0], HR: [0.096, -0.150, 0] }), neck: [0.80, 0, 1], head: [0, 0, 0], tail: { el: [-0.7, -0.1], yaw: [0.6, 1.4] } }, { SH: [0, 0.090, 0.345], HIP: [0, -0.130, 0.180], feet: { FL: [-0.056, 0.155, 0], FR: [0.056, 0.120, 0], HL: [-0.098, -0.050, 0], HR: [0.098, -0.060, 0] }, hock: { HL: 0.5, HR: 0.5 }, neck: [0.90, 0, 1], head: [0, 0, 0], tail: { el: [-0.5, 0], yaw: [0.8, 2.0] } }],
    sit: [o({ neck: [1.10, 0, 1], head: [-0.05, 0, 0] }, SIT), o({ neck: [1.10, 0.15, 1], head: [-0.05, 0.55, 0] }, SIT, { tail: { el: [-0.40, 0.05], yaw: [0.85, 2.15] } })],
    liedown: [{ SH: [0, 0.095, 0.200], HIP: [0, -0.110, 0.110], feet: { FL: [-0.060, 0.190, 0], FR: [0.060, 0.175, 0], HL: [-0.100, 0.0, 0], HR: [0.100, 0.0, 0] }, hock: { HL: 0.15, HR: 0.15 }, neck: [0.55, 0.3, 1], head: [-0.1, 0.3, 0], tail: { el: [-0.3, 0], yaw: [0.9, 2.5] } }, { SH: [0.020, 0.110, 0.110], HIP: [0.015, -0.115, 0.095], bend: -0.035, tuck: { FL: 1, FR: 1, HL: 1, HR: 1 }, neck: [0.25, 1.1, 1], head: [-0.15, 0.6, 0], ear: [0.2, 0.2], tail: { el: [-0.2, 0], yaw: [1.0, 2.75] } }],
    sleep: [CURL, o({}, CURL, { arch: 0.030, SH: [0.035, 0.118, 0.098], HIP: [0.030, -0.122, 0.095], ear: [0.35, 0.0], tail: { el: [-0.15, 0.10], yaw: [1.0, 2.65] } })],
    feed: [0, 1, 2, 3].map(i => ({ feet: ST, sh: [0, 0.01, -0.055 - 0.004 * (i & 1)], neck: [-0.55 - [0, 0.12, 0.06, 0.16][i], [0, 0.10, 0.20, 0.08][i], 1.05], head: [-0.55 + [0, 0.2, 0.05, 0.25][i], [0, 0.05, 0.12, -0.10][i], 0], jaw: i & 1 ? 0.018 : 0, tail: { el: [-0.75, -0.02 + 0.05 * i], yaw: [0.45, 0.85 + 0.10 * i] } })),
    listen: [{ feet: LOW, sh: [0, 0.005, -0.020], hip: [0, 0.01, -0.020], neck: [0.55, 0, 1.10], head: [-0.50, 0, 0.30], tail: { el: [-0.30, 0.02], yaw: [0.25, 0.30] } }, { feet: LOW, sh: [0, 0.008, -0.024], hip: [0, 0.01, -0.018], neck: [0.60, -0.12, 1.12], head: [-0.55, -0.10, -0.42], earYaw: [0.4, 0], tail: { el: [-0.24, 0.12], yaw: [0.20, 0.05] } }],
    pounce: [
      { feet: LOW, sh: [0, -0.010, -0.050], hip: [0, 0.020, -0.075], arch: 0.020, neck: [0.60, 0, 1], head: [-0.55, 0, 0], tail: { el: [-0.25, 0.0], yaw: [0.1, 0.1] } },
      { feet: LOW, SH: [0, 0.085, 0.300], HIP: [0, -0.175, 0.205], arch: 0.020, neck: [0.75, 0, 1], head: [-0.50, 0, 0], tail: { el: [-0.35, -0.05], yaw: [0.05, 0.05] } },
      o(air(0.03, 0.360, 0.72, 0.150), { feet: o(UP(0.21, 0.330), { HL: [-0.080, -0.210, 0], HR: [0.080, -0.225, 0] }), neck: [0.80, 0, 1.05], head: [-0.45, 0, 0], tail: { el: [-0.95, -0.3], yaw: [0.25, 0.70] } }),
      o(air(0.02, 0.610, 0.50, 0.145), { feet: o(UP(0.25, 0.560), DN(-0.300, 0.250)), neck: [0.45, 0, 1.05], head: [-0.55, 0, 0], tail: { el: [-0.60, -0.20], yaw: [0.25, 0.80] } }),
      o(air(0.00, 0.780, -0.05, 0.150), { arch: 0.030, feet: o(UP(0.20, 0.570), DN(-0.280, 0.520)), neck: [-0.05, 0, 1.05], head: [-0.80, 0, 0], tail: { el: [-0.10, -0.10], yaw: [0.20, 0.80] } }),
      o(air(0.00, 0.700, -0.70, 0.160), { arch: 0.040, feet: o(UP(0.18, 0.360), DN(-0.360, 0.830)), neck: [-0.85, 0, 1.05], head: [-1.15, 0, 0], tail: { el: [0.55, 0.20], yaw: [0.20, 0.60] } }),
      o(air(0.00, 0.480, -1.10, 0.160), { arch: 0.030, feet: o(UP(0.17, 0.120), DN(-0.270, 0.800)), neck: [-1.10, 0, 1.0], head: [-1.30, 0, 0], tail: { el: [0.95, 0.45], yaw: [0.20, 0.60] } }),
      o(air(0.00, 0.345, -0.95, 0.165), { arch: 0.030, feet: { FL: [-0.060, 0.165, 0], FR: [0.060, 0.145, 0], HL: [-0.085, -0.330, 0.500], HR: [0.085, -0.350, 0.460] }, neck: [-0.95, 0, 0.9], head: [-1.05, 0, 0], tail: { el: [0.80, 0.75], yaw: [0.20, 0.50] } }),
      { feet: { FL: [-0.070, 0.165, 0], FR: [0.070, 0.145, 0], HL: [-0.085, -0.200, 0], HR: [0.085, -0.230, 0] }, SH: [0, 0.110, 0.215], HIP: [0, -0.190, 0.340], arch: 0.020, neck: [-0.65, 0, 0.9], head: [-0.85, 0, 0], tail: { el: [0.25, 0.55], yaw: [0.1, 0.2] } },
      { feet: { FL: [-0.076, 0.165, 0], FR: [0.076, 0.145, 0], HL: [-0.088, -0.200, 0], HR: [0.092, -0.230, 0] }, SH: [0, 0.110, 0.225], HIP: [0, -0.200, 0.335], arch: 0.010, neck: [-0.55, 0.25, 0.95], head: [-0.75, 0.25, 0], tail: { el: [-0.20, 0.30], yaw: [0.3, 0.5] } },
      { feet: ST, sh: [0, 0, -0.010], neck: [0.60, 0, 1], head: [-0.05, 0, 0], grass: 1, tail: { el: [-0.60, 0.05], yaw: [0.4, 0.7] } },
      { feet: ST, neck: [0.62, -0.28, 1], head: [-0.10, -0.45, 0.45], ear: [0.55, 0.30], grass: 1, tail: { el: [-0.65, 0], yaw: [0.55, 1.0] } },
      { feet: ST, neck: [0.62, 0.28, 1], head: [-0.10, 0.45, -0.45], ear: [0.30, 0.55], grass: 1, tail: { el: [-0.65, 0], yaw: [0.25, 0.4] } },
      { feet: ST, neck: [0.72, 0, 1], head: [0.02, 0, 0], tail: { el: [-0.75, 0], yaw: [0.5, 0.85] } }],
  };
  MATS.grass = ['#3d5a2b', '#4d7035', '#618743', '#7a9f55', '#94b56d'];
  D.extra = (q, p) => { if (!p.grass) return; const m = q.A.mouth, c = root.AnimalPainter.cone; for (const s of [-1, 1]) q.Q.push(c(m, Q.add(m, [s * 0.055, 0.010, -0.030 + 0.012 * s]), 0.014, 0.009, 'grass', { thin: 1, db: 0.03 })); };
  SILVER.grass = MATS.grass;
  root.RedFoxIso = Q.animal(D);
  root.SilverFoxIso = Q.animal(Object.assign({}, D, { MATS: SILVER, coat: 'silver', EYE: '#d9a13c' }));
})(globalThis);
