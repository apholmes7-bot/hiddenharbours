/* Hidden Harbours: SNOWSHOE HARE (Lepus americanus).  0.50 m.  Two coats, one set of frames: brown, and white for Hard Winter.
   What it is known by: the ears with their black tips, the crouched round back, the very long hind feet. */
(function (root) {
  const Q = root.Quadruped;
  const COATS = {
    summer: { coat: ['#3f3226', '#5a4733', '#7d6448', '#a18664', '#bda27e', '#dcc7a5'], pale: ['#7f725e', '#9c8e77', '#b9ab92', '#cfc3ab', '#e0d6c2', '#ebe3d2'], foot: ['#776850', '#958469', '#b3a183', '#c9b89a', '#dccdb1'], dark: ['#1b1614', '#241d1a', '#2e2622', '#39302b', '#453a34'] },
    winter: { coat: ['#6f7f95', '#8d9bae', '#b4c0cd', '#dde3e8', '#f7f7f3'], pale: ['#6f7f95', '#8d9bae', '#adb9c7', '#d6dde4', '#f7f7f3'], foot: ['#6f7f95', '#8d9bae', '#a9b5c4', '#ccd5dd', '#e9edef'], dark: ['#1b1719', '#241f21', '#2e282a', '#393234', '#453d3f'] },
  };
  const BODY = { label: 'Snowshoe hare', length_m: 0.50, total_m: 0.50, height_m: 0.24, side_px: [16, 16], mass_kg: 1.6, width_m: 0.15,
    sh: [0.080, 0.128], hip: [-0.105, 0.128], chest: 0.066, waist: 0.080, haunch: 0.092, wide: 0.92, arch: 0.040, breast: [0.015, 0.054], rump: [0.028, 0.062],
    neckAt: [0.02, 0.030], neck: 0.065, neckR: [0.056, 0.048], headR: 0.050, headW: 1.05, skull: [0.55, 0.86], muz: [0.078, 0.030, 0.022, 0.18], nose: 0.012,
    ear: { at: [0.028, -0.014, 0.034], len: 0.145, r: [0.021, 0.033, 0.021], mid: 0.55, out: 0.28, back: 0.12, thin: 0.85, fix: [2, 1] }, eye: [0.040, 0.024, 0.014, 1.0, 0.25],
    rest: { F: [0.036, 0.115], H: [0.070, -0.030] },
    fore: { at: [0.00, 0.032, -0.020], up: 0.062, lo: 0.078, r: [0.030, 0.022, 0.020], pawR: 0.020, paw: 0.022 },
    hind: { at: [0.02, 0.052, -0.020], up: 0.095, lo: 0.095, meta: 0.105, hockA: 0.10, hockK: 0, r: [0.066, 0.042, 0.024, 0.024], pawR: 0.024, paw: 0.030 },
    tail: { at: [0.070, 0.000], len: 0.045, r: [0.026, 0.030, 0.022], el: [0.5, 0.9] } };
  const matOf = {
    trunk: (h) => h.n[2] < -0.45 ? 'pale' : 'coat', breast: (h) => h.n[2] < -0.1 ? 'pale' : 'coat', neck: 'coat', head: (h) => h.z < -0.024 ? 'pale' : 'coat', muzzle: (h) => h.z < -0.010 ? 'pale' : 'coat',
    ear: (e) => e.t > 0.86 ? 'dark' : e.front ? 'pale' : 'coat', fore: (k) => k < 1 ? 'coat' : 'foot', hind: (k) => k < 2 ? 'coat' : 'foot', tail: () => 'pale' };
  const D = { EDGE: { foot: 0.085, rows: 5, least: 5, second: 4, skip: ['dark'] }, W: 48, H: 48, pivot: [24, 35], BODY, matOf, EYE: '#120e0d' };
  // ---- states ------------------------------------------------------------------------------------------------------
  D.ANIMS = { stand: { n: 2, ms: 620 }, creep: { n: 6, ms: 110 }, hop: { n: 6, ms: 85 }, run: { n: 6, ms: 45 }, alert: { n: 2, ms: 480 }, rise: { n: 3, ms: 110 }, upright: { n: 4, ms: 520 }, feed: { n: 4, ms: 160 }, wash: { n: 4, ms: 170 }, sit: { n: 2, ms: 760 }, liedown: { n: 2, ms: 160 }, sleep: { n: 2, ms: 1100 } };
  D.AORDER = ['stand', 'creep', 'hop', 'run', 'alert', 'rise', 'upright', 'feed', 'wash', 'sit', 'liedown', 'sleep'];
  D.MOTION = {
    stand: { v: 0, loop: true, camera: 'Resting' }, creep: { v: 0.36, loop: true, camera: 'Resting', note: 'the slow feeding hop; a hare has no walk and no trot' }, hop: { v: 1.60, loop: true, camera: 'Resting', note: 'its everyday pace; also goes to cover' },
    run: { v: 8.00, loop: true, camera: 'Sliding', note: 'the flight, in long bounds: faster than a sprinting player (5.5)' }, alert: { v: 0, loop: true, camera: 'Alert' },
    rise: { v: 0, loop: false, next: 'upright', reverse: 'stand', camera: 'Alert', moment: 'sitting up, ears high', part: 'in', note: 'played backwards it goes down again' }, upright: { v: 0, loop: true, hold_s: [5, 9], next: 'stand', camera: 'Alert', moment: 'sitting up, ears high', part: 'hold', note: 'turns one ear' },
    feed: { v: 0, loop: true, camera: 'Resting' }, wash: { v: 0, loop: true, cycles: [2, 4], camera: 'Resting' }, sit: { v: 0, loop: true, camera: 'Resting', note: 'crouched small, ears half down' }, liedown: { v: 0, loop: false, next: 'sleep', reverse: 'sit', camera: 'Resting', note: 'played backwards it wakes' }, sleep: { v: 0, loop: true, camera: 'Resting' },
  };
  D.TRANSITIONS = [['stand', 'creep'], ['creep', 'stand'], ['stand', 'hop'], ['hop', 'stand'], ['hop', 'run'], ['run', 'hop'], ['stand', 'alert'], ['alert', 'stand'], ['alert', 'hop'], ['alert', 'run'], ['stand', 'rise'], ['rise', 'upright'], ['upright', 'stand'], ['upright', 'alert'], ['stand', 'feed'], ['feed', 'stand'], ['feed', 'creep'], ['creep', 'feed'], ['feed', 'alert'], ['stand', 'wash'], ['wash', 'stand'], ['wash', 'alert'], ['stand', 'sit'], ['sit', 'stand'], ['sit', 'alert'], ['sit', 'liedown'], ['liedown', 'sleep'], ['sleep', 'sit'], ['sleep', 'alert']];
  D.MOMENTS = { 'sitting up, ears high': { states: ['rise', 'upright'], hours: [[5, 9], [18, 22]], hold_min_s: 5 } };

  const C = Q.cycle, sin = Math.sin, cos = Math.cos, o = Object.assign, HOP = { HL: 0, HR: 0, FL: 0.56, FR: 0.50 }, ha = (n, f) => Array.from({ length: n }, (_, i) => ({ HL: f(i / n), HR: f(i / n) }));
  /* the long hind foot rolls up on its toe behind and comes forward flat */
  const roll = (n, k) => (p, i) => { const u = i / n, a = u < 0.2 ? 0.15 + 2.5 * u : u < 0.65 ? 0.95 * k : Math.max(0.15, 0.95 * k - (u - 0.65) * 3); return { HL: a, HR: a }; }, SITF = { FL: [-0.032, 0.095, 0], FR: [0.032, 0.095, 0], HL: [-0.076, -0.010, 0], HR: [0.076, -0.010, 0] };
  const UPR = { SH: [0, -0.020, 0.262], HIP: [0, -0.075, 0.105], arch: 0.0, feet: { FL: [-0.034, 0.050, 0.150], FR: [0.034, 0.050, 0.150], HL: [-0.078, 0.010, 0], HR: [0.078, 0.010, 0] }, toe: { FL: -1.2, FR: -1.2 }, neck: [1.35, 0, 1.05] };
  D.POSE = {
    stand: [{ neck: [0.92, 0, 1.05], head: [-0.10, 0, 0], ear: [0, 0] }, { neck: [0.86, 0, 1.05], head: [-0.06, 0.45, 0], ear: [0, 0.25], sh: [0, 0, 0.006] }],
    creep: C(D, 6, 110, { v: 0.36, duty: 0.50, lift: 0.028, at: HOP }, (p, i) => ({ sh: [0, 0.010 * sin(p), 0.010 * sin(p)], hip: [0, 0.012 * cos(p), 0.018 - 0.018 * cos(p)], arch: 0.040 + 0.012 * cos(p), neck: [0.35 + 0.15 * sin(p), 0, 1], head: [-0.25, 0, 0], ear: [0.12, 0.12], hock: roll(6, 0.8)(p, i) })),
    hop: C(D, 6, 85, { v: 1.60, duty: 0.17, dutyF: 0.17, lift: 0.075, over: 0.030, fwdF: -0.022, at: HOP }, (p, i) => ({ sh: [0, 0.022 * sin(p), 0.024 + 0.045 * sin(p + 0.2)], hip: [0, -0.012 * sin(p), 0.040 - 0.040 * cos(p - 0.4)], arch: 0.042 - 0.030 * sin(p), neck: [0.62 + 0.18 * sin(p), 0, 1], head: [-0.12, 0, 0], ear: [0.10 + 0.10 * sin(p), 0.10 + 0.10 * sin(p)], hock: roll(6, 1)(p, i) })),
    run: C(D, 6, 45, { v: 8.00, duty: 0.08, lift: 0.085, over: 0.085, at: { HL: 0, HR: 0, FL: 0.55, FR: 0.46 } }, (p, i) => ({ sh: [0, 0.050 * sin(p), 0.030 + 0.050 * sin(p - 0.4)], hip: [0, -0.050 * sin(p), 0.045 - 0.050 * cos(p - 0.2)], arch: 0.032 - 0.036 * sin(p), neck: [0.40 + 0.20 * sin(p), 0, 1.05], head: [-0.06, 0, 0], ear: [0.42, 0.42], hock: roll(6, 1.25)(p, i) })),
    alert: [{ sh: [0, 0.004, 0.024], neck: [1.10, 0, 1.15], head: [0.0, 0, 0], ear: [-0.06, -0.06] }, { sh: [0, 0.006, 0.028], neck: [1.10, 0, 1.18], head: [0.02, -0.35, 0], ear: [-0.06, 0.05], earYaw: [0, 0.9] }],
    rise: [{ SH: [0, 0.050, 0.170], HIP: [0, -0.090, 0.120], feet: o({}, SITF, { FL: [-0.032, 0.095, 0.02], FR: [0.032, 0.095, 0.02] }), neck: [1.0, 0, 1], head: [-0.05, 0, 0] }, { SH: [0, 0.012, 0.222], HIP: [0, -0.080, 0.110], feet: o({}, UPR.feet, { FL: [-0.034, 0.075, 0.095], FR: [0.034, 0.075, 0.095] }), neck: [1.2, 0, 1], head: [-0.05, 0, 0] }, o({}, UPR, { SH: [0, -0.014, 0.254], head: [0.02, 0, 0] })],
    upright: [o({ head: [0.0, 0, 0], ear: [-0.10, -0.10] }, UPR), o({ head: [0.0, 0.30, 0], ear: [-0.10, 0.20], earYaw: [0, 1.1] }, UPR, { neck: [1.35, 0.3, 1.0] }), o({ head: [0.02, 0.55, 0], ear: [-0.10, 0.28], earYaw: [0, 1.5] }, UPR, { SH: [0, -0.020, 0.266] }), o({ head: [0.0, -0.35, 0], ear: [0.05, -0.10], earYaw: [-0.9, 0] }, UPR)],
    feed: [0, 1, 2, 3].map(i => ({ sh: [0, 0.008, -0.022], neck: [-0.20 - 0.10 * (i & 1), [0, 0.18, 0.30, -0.18][i], 1.05], head: [-0.55 + 0.12 * (i & 1), [0, 0.1, 0.1, -0.1][i], 0], ear: [[0.15, 0.05, 0.15, 0.30][i], [0.15, 0.25, 0.05, 0.10][i]] })),
    wash: [0, 1, 2, 3].map(i => ({ SH: [0, 0.010, 0.215], HIP: [0, -0.080, 0.108], feet: { FL: [-0.026, 0.085, [0.200, 0.255, 0.215, 0.180][i]], FR: [0.026, 0.085, [0.180, 0.215, 0.255, 0.200][i]], HL: [-0.078, 0.005, 0], HR: [0.078, 0.005, 0] }, toe: { FL: 0.8, FR: 0.8 }, neck: [[0.95, 0.95, 0.95, 1.20][i], [0, -0.2, 0.2, 0.25][i], [1, 1, 1, 1.15][i]], head: [-0.65, [0, -0.2, 0.2, 0.3][i], [0, 0.35, -0.35, 0][i]], ear: [[0, 0.7, 0.1, 0.1][i], [0.1, 0.1, 0.7, 0][i]] })),
    sit: [{ sh: [0, -0.010, -0.018], hip: [0, 0.010, -0.018], neck: [0.70, 0, 0.8], head: [-0.05, 0, 0], ear: [0.40, 0.40] }, { sh: [0, -0.010, -0.012], hip: [0, 0.010, -0.010], neck: [0.75, 0, 0.9], head: [-0.05, 0.35, 0], ear: [0.40, 0.12] }],
    liedown: [{ sh: [0, -0.006, -0.032], hip: [0, 0.008, -0.026], arch: 0.032, neck: [0.55, 0, 0.8], head: [-0.05, 0, 0], ear: [0.55, 0.55] }, { sh: [0, 0, -0.044], hip: [0, 0.006, -0.034], arch: 0.026, neck: [0.40, 0, 0.8], head: [-0.05, 0, 0], ear: [0.72, 0.72], tuck: { FL: 1, FR: 1 } }],
    sleep: [{ sh: [0, 0, -0.048], hip: [0, 0.006, -0.036], arch: 0.022, neck: [0.30, 0, 0.8], head: [-0.05, 0, 0], ear: [0.85, 0.85], shut: true, tuck: { FL: 1, FR: 1 } }, { sh: [0, 0.004, -0.040], hip: [0, 0.0, -0.026], arch: 0.034, neck: [0.36, 0, 0.8], head: [-0.05, 0.12, 0], ear: [0.85, 0.68], shut: true, tuck: { FL: 1, FR: 1 } }],
  };
  root.SnowshoeHareIso = Q.animal(Object.assign({}, D, { MATS: COATS.summer, coat: 'summer' }));
  root.SnowshoeHareWinterIso = Q.animal(Object.assign({}, D, { MATS: COATS.winter, coat: 'winter' }));
  root.SnowshoeHareIso.COATS = COATS;
})(globalThis);
