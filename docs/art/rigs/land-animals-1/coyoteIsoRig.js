/* Hidden Harbours: EASTERN COYOTE (Canis latrans).  1.2 m nose to the tip of its hanging tail, 0.55 m at the shoulder.
   What it is known by: long legs, grey-brown coat, the tail carried low with a dark tip. */
(function (root) {
  const Q = root.Quadruped;
  const MATS = {
    coat: ['#4c453c', '#655b4e', '#857866', '#9f917b', '#b7a98f', '#cfc3ab'],
    saddle: ['#37332f', '#49443d', '#5f584e', '#756c5f', '#8b8171', '#a89d8b'],
    tan: ['#604a34', '#7b6044', '#9c7d59', '#b5966e', '#caad85'],
    cream: ['#80745f', '#9d9079', '#bdb096', '#d2c7ae', '#e2d9c4'],
    dark: ['#1d1a18', '#25211e', '#2e2925', '#38322d', '#433c36'],
  };
  const BODY = { label: 'Coyote', length_m: 1.20, total_m: 1.20, height_m: 0.55, side_px: [38, 38], mass_kg: 16, width_m: 0.20,
    sh: [0.185, 0.470], hip: [-0.250, 0.465], chest: 0.112, waist: 0.072, haunch: 0.092, wide: 0.80, wideF: 1.26, arch: 0.0, breast: [0.055, 0.084], rump: [0.05, 0.062],
    neckAt: [0.045, 0.035], neck: 0.180, neckR: [0.088, 0.058], headR: 0.070, headW: 1.12, skull: [0.55, 0.80], muz: [0.190, 0.038, 0.022, 0.30], nose: 0.020, cheek: [0.048, 0.010, -0.026, 0.038],
    ear: { at: [0.046, -0.014, 0.042], len: 0.105, r: [0.044, 0.013], out: 0.24, back: 0.14, thin: 0.8 }, eye: [0.040, 0.066, 0.020, 0.75, 0.7],
    rest: { F: [0.080, 0.200], H: [0.068, -0.290] },
    fore: { at: [0.00, 0.072, -0.050], up: 0.215, lo: 0.242, r: [0.058, 0.032, 0.0235], pawR: 0.025, paw: 0.032 },
    hind: { at: [0.00, 0.040, -0.030], up: 0.180, lo: 0.185, meta: 0.140, hockA: 1.32, hockK: 1.6, r: [0.062, 0.040, 0.025, 0.0225], pawR: 0.025, paw: 0.032 },
    tail: { at: [0.06, 0.020], len: 0.42, r: [0.034, 0.048, 0.056, 0.050, 0.020], el: [-1.15, -0.95] } };
  const matOf = {
    trunk: (h) => h.n[2] < -0.60 ? 'cream' : h.p[2] > 0.485 && Math.abs(h.p[0]) < 0.058 ? 'saddle' : 'coat', breast: (h) => h.n[2] < 0.05 && h.n[1] > 0.2 ? 'cream' : 'coat', rump: 'coat',
    neck: (h) => h.n[2] < -0.15 && h.n[1] > 0.1 ? 'cream' : 'coat', head: (h) => h.z < -0.022 ? 'cream' : 'coat', cheek: (h) => h.z < -0.006 ? 'cream' : 'coat',
    muzzle: (h) => h.z < -0.024 ? 'cream' : 'tan', ear: (e) => e.front ? 'cream' : 'tan',
    fore: () => 'tan', hind: (k) => k === 0 ? 'coat' : 'tan', tail: (t) => t > 0.76 ? 'dark' : t < 0.12 ? 'coat' : 'coat' };
  const D = { EDGE: { foot: 0.16, rows: 7, least: 4, skip: ['dark', 'eye'] }, W: 64, H: 64, pivot: [32, 46], BODY, MATS, matOf, EYE: '#191410' };
  /* the head by hand where the solids gave a square post: from straight behind and straight before.  Two pricked ears with a gap
     between them, the round back of the head, and a dark step where it stands before the neck.  Every other view keeps the solids. */
  D.HEAD = { el: -0.05, key: { T: ['tan', 3], t: ['tan', 2], u: ['tan', 1], C: ['cream', 4], c: ['cream', 3], d: ['cream', 2], G: ['coat', 4], g: ['coat', 3], h: ['coat', 2], k: ['coat', 1], N: ['dark', 1], e: ['eye', 0] },
    views: {
      0: ['T....t.', 'Tt..tu.', 'TtGGtu.', '.GGGgh.', '.GGggh.', '.kgghk.', '..kkk..'],
      4: ['T.....t.', 'TC...cu.', 'TCGGGcu.', '.GGGggh.', '.GeGgeh.', '.CCTTcd.', '..CTTd..', '...NN...'],
    }, at: { 0: [3, 4], 4: [3, 4] } };
  MATS.eye = ['#191410', '#191410', '#191410', '#191410', '#191410'];
  // ---- states ------------------------------------------------------------------------------------------------------
  D.ANIMS = { stand: { n: 2, ms: 700 }, walk: { n: 8, ms: 100 }, trot: { n: 8, ms: 65 }, run: { n: 6, ms: 55 }, alert: { n: 2, ms: 560 }, sitdown: { n: 2, ms: 150 }, sit: { n: 2, ms: 760 }, liedown: { n: 2, ms: 180 }, sleep: { n: 2, ms: 1200 }, feed: { n: 4, ms: 170 }, headback: { n: 3, ms: 140 }, howl: { n: 8, ms: 375 }, lull: { n: 2, ms: 650 } };
  D.AORDER = ['stand', 'walk', 'trot', 'run', 'alert', 'sitdown', 'sit', 'liedown', 'sleep', 'feed', 'headback', 'howl', 'lull'];
  const MO = 'howling';
  D.MOTION = {
    stand: { v: 0, loop: true, camera: 'Resting' }, walk: { v: 0.95, loop: true, camera: 'Resting' }, trot: { v: 2.60, loop: true, camera: 'Resting', note: 'how it crosses a field; also to cover' }, run: { v: 9.00, loop: true, camera: 'Sliding', note: 'the flight. It always leaves; it never comes at anyone' }, alert: { v: 0, loop: true, camera: 'Alert' },
    sitdown: { v: 0, loop: false, next: 'sit', reverse: 'stand', camera: 'Resting' }, sit: { v: 0, loop: true, camera: 'Resting' }, liedown: { v: 0, loop: false, next: 'sleep', reverse: 'sit', camera: 'Resting' }, sleep: { v: 0, loop: true, camera: 'Resting' }, feed: { v: 0, loop: true, camera: 'Resting', note: 'nosing in the grass; berries, beetles' },
    headback: { v: 0, loop: false, next: 'howl', reverse: 'sit', camera: 'Resting', moment: MO, part: 'in', note: 'from the sit; played backwards the head comes down' }, howl: { v: 0, loop: true, cycles: [1, 1], next: 'lull', camera: 'Resting', moment: MO, part: 'act', note: 'one loop is one howl of 3 s; the sound belongs to the audio lane' }, lull: { v: 0, loop: true, hold_s: [1.3, 3], next: 'howl', camera: 'Resting', moment: MO, part: 'hold', note: 'head still high, listening for an answer' },
  };
  D.TRANSITIONS = [['stand', 'walk'], ['walk', 'stand'], ['walk', 'trot'], ['trot', 'walk'], ['trot', 'stand'], ['stand', 'trot'], ['trot', 'run'], ['run', 'trot'], ['alert', 'run'], ['stand', 'alert'], ['alert', 'stand'], ['alert', 'trot'], ['walk', 'alert'], ['trot', 'alert'], ['feed', 'alert'], ['sit', 'alert'], ['lull', 'alert'], ['howl', 'alert'], ['stand', 'sitdown'], ['sitdown', 'sit'], ['sit', 'stand'], ['sit', 'liedown'], ['liedown', 'sleep'], ['sleep', 'sit'], ['stand', 'feed'], ['feed', 'stand'], ['sit', 'headback'], ['headback', 'howl'], ['howl', 'lull'], ['lull', 'howl'], ['howl', 'headback'], ['headback', 'sit']];
  D.MOMENTS = { [MO]: { states: ['headback', 'howl', 'lull'], hours: [[20, 6]], hold_min_s: 1.3 } };
  const C = Q.cycle, sin = Math.sin, cos = Math.cos, o = Object.assign, F4 = (a) => ({ FL: a[0], FR: a[1], HL: a[2], HR: a[3] }), ALL = { FL: 1, FR: 1, HL: 1, HR: 1 };
  const ST = { FL: [-0.084, 0.240, 0], FR: [0.084, 0.150, 0], HL: [-0.070, -0.240, 0], HR: [0.074, -0.360, 0] }, W4 = { HL: 0, FL: 0.75, HR: 0.5, FR: 0.25 };
  const SIT = { SH: [0, 0.110, 0.500], HIP: [0, -0.130, 0.165], arch: -0.006, feet: F4([[-0.060, 0.190, 0], [0.060, 0.170, 0], [-0.115, 0.010, 0], [0.115, 0.010, 0]]), hock: { HL: 0.15, HR: 0.15 }, tail: { el: [-0.35, 0], yaw: [0.6, 1.3] } };
  const UPH = (i, a, h, jaw) => o({}, SIT, { SH: [0, 0.095, 0.515], neck: [a, 0, 1.05], head: [h, 0, 0], ear: [0.40, 0.40], jaw });
  D.POSE = {
    stand: [{ feet: ST, neck: [0.55, 0, 1], head: [-0.05, 0, 0], tail: { el: [-1.0, -0.72], yaw: [0.35, 0.65] } }, { feet: ST, neck: [0.50, 0.1, 1], head: [-0.05, 0.45, 0], tail: { el: [-1.05, -0.75], yaw: [0.3, 0.95] } }],
    walk: C(D, 8, 100, { v: 0.95, duty: 0.50, lift: 0.070, at: W4 }, (p) => ({ sh: [0, 0, -0.012 + 0.006 * cos(2 * p)], hip: [0, 0, -0.012 - 0.006 * cos(2 * p)], neck: [0.32 + 0.05 * cos(2 * p), 0, 1], head: [-0.06, 0, 0], tail: { el: [-1.15, -0.85], yaw: [0.15 * sin(p), 0.40 * sin(p - 0.6)] } })),
    trot: C(D, 8, 65, { v: 2.60, duty: 0.32, lift: 0.095, at: { HL: 0, FR: 0, HR: 0.5, FL: 0.5 } }, (p) => ({ sh: [0, 0, -0.030 + 0.018 * cos(2 * p - 0.9)], hip: [0, 0, -0.030 + 0.018 * cos(2 * p - 0.9)], neck: [0.26, 0, 1.02], head: [0, 0, 0], tail: { el: [-0.95, -0.60 + 0.08 * cos(2 * p)], yaw: [0.06 * sin(p), 0.22 * sin(p - 0.7)] } })),
    run: C(D, 6, 55, { v: 9.00, duty: 0.14, lift: 0.120, over: 0.150, at: { HL: 0, HR: 0.92, FL: 0.52, FR: 0.42 }, fwdH: 0.04 }, (p) => ({ sh: [0, 0.015 - 0.045 * cos(p - 0.5), -0.075 - 0.028 * cos(p - 0.3)], hip: [0, 0.015 + 0.050 * cos(p - 0.5), -0.070 + 0.030 * cos(p - 0.3)], arch: 0.042 * cos(p - 0.4), neck: [0.12 - 0.10 * cos(p), 0, 1.08], head: [0.04, 0, 0], ear: [0.55, 0.55], tail: { el: [-0.45 + 0.18 * sin(p), -0.10 + 0.16 * sin(p - 0.9)], yaw: [0, 0] } })),
    alert: [{ feet: ST, sh: [0, 0.005, 0.012], neck: [0.95, 0, 1.10], head: [0, 0, 0], tail: { el: [-1.15, -0.85], yaw: [0.35, 0.5] } }, { feet: ST, sh: [0, 0.005, 0.015], neck: [1.0, 0, 1.12], head: [0.03, -0.30, 0], earYaw: [0, 0.9], tail: { el: [-1.1, -0.75], yaw: [0.3, 0.35] } }],
    sitdown: [{ SH: [0, 0.165, 0.470], HIP: [0, -0.200, 0.345], feet: o({}, ST, { HL: [-0.105, -0.120, 0], HR: [0.105, -0.160, 0] }), neck: [0.60, 0, 1], head: [-0.05, 0, 0], tail: { el: [-1.0, -0.6], yaw: [0.5, 1.0] } }, { SH: [0, 0.130, 0.485], HIP: [0, -0.155, 0.245], feet: F4([[-0.070, 0.200, 0], [0.070, 0.165, 0], [-0.112, -0.050, 0], [0.112, -0.060, 0]]), hock: { HL: 0.5, HR: 0.5 }, neck: [0.75, 0, 1], head: [-0.05, 0, 0], tail: { el: [-0.7, -0.1], yaw: [0.6, 1.2] } }],
    sit: [o({ neck: [1.0, 0, 1], head: [-0.05, 0, 0] }, SIT), o({ neck: [1.0, 0.15, 1], head: [-0.05, 0.55, 0] }, SIT, { tail: { el: [-0.35, 0.05], yaw: [0.55, 1.05] } })],
    liedown: [{ SH: [0, 0.130, 0.270], HIP: [0, -0.140, 0.140], feet: F4([[-0.070, 0.260, 0], [0.070, 0.240, 0], [-0.115, 0.010, 0], [0.115, 0.010, 0]]), hock: { HL: 0.12, HR: 0.12 }, neck: [0.50, 0.3, 1], head: [-0.1, 0.3, 0], tail: { el: [-0.3, 0], yaw: [0.7, 1.9] } }, { SH: [0.025, 0.150, 0.140], HIP: [0.020, -0.150, 0.115], bend: -0.040, tuck: ALL, neck: [0.25, 1.0, 1], head: [-0.15, 0.6, 0], ear: [0.2, 0.2], tail: { el: [-0.2, 0], yaw: [0.9, 2.5] } }],
    sleep: [0, 1].map(i => ({ SH: [0.045, 0.150, 0.115 + 0.010 * i], HIP: [0.035, -0.155, 0.105 + 0.010 * i], bend: -0.075, arch: 0.010 + 0.022 * i, tuck: ALL, neck: [-0.10, 1.75, 0.95], head: [-0.20, 0.85, 0], ear: [0.35, i ? 0 : 0.35], shut: true, tail: { el: [-0.2, 0.10 * i], yaw: [1.0, 2.85 - 0.3 * i] } })),
    feed: [0, 1, 2, 3].map(i => ({ feet: ST, sh: [0, 0.02, -0.090 - 0.004 * (i & 1)], neck: [-0.75 - [0, 0.12, 0.06, 0.16][i], [0, 0.10, 0.20, -0.16][i], 1.15], head: [-0.62 + [0, 0.2, 0.05, 0.25][i], [0, 0.05, 0.12, -0.10][i], 0], jaw: i & 1 ? 0.02 : 0, tail: { el: [-1.2, -0.95], yaw: [0.45, 0.80 + 0.12 * i] } })),
    headback: [UPH(0, 1.10, 0.25, 0), UPH(1, 1.20, 0.60, 0), UPH(2, 1.30, 0.90, 0.010)],
    howl: [0, 1, 2, 3, 4, 5, 6, 7].map(i => { const k = [0.55, 0.85, 1, 1, 0.95, 1, 0.75, 0.35][i]; return o(UPH(i, 1.32 + 0.06 * k, 0.92 + 0.22 * k, 0.014 + 0.026 * k), { SH: [0, 0.090 + 0.004 * (i & 1), 0.508 + 0.008 * k], head: [0.92 + 0.22 * k, [0, 0.06, 0.14, 0.22, 0.10, -0.06, -0.14, -0.08][i], 0], ear: [0.45 + 0.35 * k, 0.45 + 0.35 * k], tail: { el: [-0.35, 0.02 * i], yaw: [0.6, 1.3 - 0.09 * i] } }); }),
    lull: [UPH(0, 1.15, 0.22, 0), o(UPH(1, 1.12, 0.14, 0), { neck: [1.12, 0.12, 1.05], head: [0.14, 0.40, 0], ear: [0, 0.1], earYaw: [0, 0.8] })],
  };
  root.CoyoteIso = Q.animal(D);
})(globalThis);
