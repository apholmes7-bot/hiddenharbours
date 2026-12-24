/* Hidden Harbours: RACCOON (Procyon lotor).  0.80 m with its tail.
   What it is known by: the round high back, the black mask on a pale face, the ringed tail. */
(function (root) {
  const Q = root.Quadruped;
  const MATS = {
    coat: ['#37353a', '#4b494d', '#656265', '#807c7c', '#9b9692', '#b9b4ae'],
    pale: ['#7c776f', '#9b958b', '#bbb5a9', '#d2cdc1', '#e4e0d5'],
    face: ['#a39d91', '#bdb7ab', '#d3cdc1', '#e4dfd4', '#f0ece3'],
    mask: ['#151417', '#19181b', '#201e21', '#272528', '#2f2d30'],
    ring: ['#1a191c', '#232124', '#2c2a2d', '#373437', '#434042'],
    paw: ['#211f21', '#2b292a', '#363334', '#433f3f', '#514c4b'],
    dark: ['#121113', '#19181a', '#201e20', '#282628', '#312e30'],
  };
  const BODY = { label: 'Raccoon', length_m: 0.80, total_m: 0.80, height_m: 0.30, side_px: [26, 26], mass_kg: 8, width_m: 0.24,
    sh: [0.150, 0.190], hip: [-0.120, 0.225], chest: 0.094, waist: 0.112, haunch: 0.118, wide: 0.98, arch: 0.035, breast: [0.02, 0.070], rump: [0.03, 0.080],
    neckAt: [0.03, 0.010], neck: 0.085, neckR: [0.078, 0.062], headR: 0.076, headW: 1.22, skull: [0.40, 0.80], muz: [0.138, 0.038, 0.024, 0.42], nose: 0.018, cheek: [0.060, 0.010, -0.004, 0.040],
    ear: { at: [0.056, -0.020, 0.036], len: 0.048, r: [0.028, 0.020], out: 0.30, back: 0.10, thin: 0.7 }, eye: [0.034, 0.062, 0.010, 0.7, 0.75],
    rest: { F: [0.076, 0.170], H: [0.088, -0.135] },
    fore: { at: [0.00, 0.058, -0.030], up: 0.095, lo: 0.110, r: [0.046, 0.034, 0.024], pawR: 0.023, paw: 0.034 },
    hind: { at: [0.00, 0.064, -0.050], up: 0.100, lo: 0.095, meta: 0.070, hockA: 0.75, hockK: 1.5, r: [0.066, 0.044, 0.028, 0.025], pawR: 0.024, paw: 0.034 },
    tail: { at: [0.06, -0.010], len: 0.32, r: [0.044, 0.056, 0.060, 0.056, 0.050, 0.026], el: [-0.15, 0.55] } };
  /* the face, in the head's own axes (y to the nose, z up): a brow, the band from cheek to cheek over both eyes, the muzzle.  It is told
     apart by height alone, two pixels deep, so that it holds in every heading and at every tilt of the head. */
  const face = (h) => h.y < -0.004 ? (h.z < -0.020 ? 'pale' : 'coat') : h.z > 0.062 ? 'coat' : h.z > 0.034 ? 'face' : h.z > -0.026 && h.y < 0.092 ? 'mask' : 'face';
  const matOf = {
    trunk: 'coat', neck: 'coat',
    head: face, cheek: face, muzzle: () => 'face', ear: (e) => e.t > 0.35 || e.front ? 'pale' : 'coat',
    fore: (k) => k < 1 ? 'coat' : 'paw', hind: (k) => k < 2 ? 'coat' : 'paw', tail: (t) => Math.floor(Math.min(0.99, t) * 5) % 2 === 0 ? 'ring' : 'pale' };
  const D = { EDGE: { foot: 0.09, rows: 5, least: 4, skip: ['dark', 'mask', 'ring', 'paw'] }, W: 64, H: 64, pivot: [32, 46], BODY, MATS, matOf, EYE: '#0d0c0e' };
  /* the head, by hand, for the eight ways it can face: light brow, dark band from cheek to cheek over both eyes, light muzzle, dark nose.
     The light comes from the upper left, so the left and right views are not each other's mirror. */
  D.HEAD = { el: -0.10, key: { G: ['coat', 4], g: ['coat', 3], h: ['coat', 2], k: ['coat', 1], E: ['face', 3], e: ['face', 1], W: ['face', 4], w: ['face', 3], u: ['face', 2], M: ['mask', 1], m: ['mask', 3], N: ['dark', 1] },
    views: {
      0: ['EE....ee', 'EkGGgkke', '.GGGGgg.', 'GGGGgggh', 'GGGggghh', '.ggghhh.'],
      1: ['EE...ee.', 'EkGGgke.', '.GGGgWW.', 'GGGggMMw', 'GGgghMMw', '.gghhwNN'],
      2: ['..EE....', '.gEEGg..', 'gGGWWW..', 'ggWMMMM.', 'gwMMMMWN', '.wwwwuuN'],
      3: ['.EE...ee.', '.EGGGgge.', '.GGWWWWw.', 'gGMMMMMMw', 'gwMMMMMMw', '.wwwWWWNN', '....uwwN.'],
      4: ['EE....ee', 'EGGGGgge', 'GWWWWWwg', 'MMMMMMMM', 'WMMMMMMu', '.WWWWww.', '..wNNu..'],
      5: ['.EE...ee.', '.EGGGgge.', '.WWWWwgg.', 'WMMMMMMgh', 'WMMMMMMuh', 'NNWWwwuu.', '.Nwww....'],
      6: ['....ee..', '..GGeeg.', '..WWWggg', '.MMMMwgg', 'NWMMMMuh', 'NWWwwuu.'],
      7: ['.EE...ee', '.EkGGgke', '.WWGGgg.', 'WMMGgggh', 'WMMggghh', 'NNwgghh.'],
    }, at: { 0: [4, 3], 1: [4, 3], 2: [3, 3], 3: [4, 3], 4: [4, 4], 5: [4, 3], 6: [4, 3], 7: [4, 3] } };
  // ---- states ------------------------------------------------------------------------------------------------------
  D.ANIMS = { stand: { n: 2, ms: 640 }, walk: { n: 8, ms: 100 }, trot: { n: 8, ms: 70 }, run: { n: 6, ms: 60 }, alert: { n: 2, ms: 520 }, sitdown: { n: 2, ms: 140 }, sit: { n: 2, ms: 700 }, liedown: { n: 2, ms: 170 }, sleep: { n: 2, ms: 1100 }, feed: { n: 4, ms: 170 }, climb: { n: 6, ms: 130 }, look: { n: 2, ms: 620 }, reach: { n: 8, ms: 160 } };
  D.AORDER = ['stand', 'walk', 'trot', 'run', 'alert', 'sitdown', 'sit', 'liedown', 'sleep', 'feed', 'climb', 'look', 'reach'];
  D.MOTION = {
    stand: { v: 0, loop: true, camera: 'Resting' }, walk: { v: 0.55, loop: true, camera: 'Resting', note: 'the flat-footed shuffle' }, trot: { v: 1.40, loop: true, camera: 'Resting', note: 'going between bins; also to cover' }, run: { v: 6.00, loop: true, camera: 'Sliding', note: 'the flight, a humped gallop: faster than life (a raccoon does about 6.7 at best), so that a sprint (5.5) never catches it' },
    alert: { v: 0, loop: true, camera: 'Alert' }, sitdown: { v: 0, loop: false, next: 'sit', reverse: 'stand', camera: 'Resting' }, sit: { v: 0, loop: true, camera: 'Resting' }, liedown: { v: 0, loop: false, next: 'sleep', reverse: 'sit', camera: 'Resting' }, sleep: { v: 0, loop: true, camera: 'Resting' },
    feed: { v: 0, loop: true, camera: 'Resting', note: 'both hands feeling about before it: clams on the flats, the foot of a bin' },
    climb: { v: 0, loop: false, next: 'look', reverse: 'stand', travel: 0.65, travelFrames: [2, 6], rise: 1.02, camera: 'Sliding', moment: 'paws in the bin', part: 'in', note: 'pivot on the ground beside the bin; the rise is in the drawing. Played backwards it climbs down' },
    look: { v: 0, loop: true, perch: true, hold_s: [1.5, 3], next: 'reach', camera: 'Alert', moment: 'paws in the bin', part: 'hold', note: 'crouched on the edge, looking round. Pivot = the surface under its feet' },
    reach: { v: 0, loop: true, perch: true, cycles: [2, 3], next: 'look', camera: 'Resting', moment: 'paws in the bin', part: 'act', note: 'both arms in to the shoulder. What is under the edge before it is not drawn: the bin is in front' },
  };
  D.TRANSITIONS = [['stand', 'walk'], ['walk', 'stand'], ['walk', 'trot'], ['trot', 'walk'], ['trot', 'stand'], ['stand', 'trot'], ['trot', 'run'], ['run', 'trot'], ['alert', 'run'], ['stand', 'alert'], ['alert', 'stand'], ['alert', 'trot'], ['walk', 'alert'], ['trot', 'alert'], ['feed', 'alert'], ['sit', 'alert'], ['stand', 'sitdown'], ['sitdown', 'sit'], ['sit', 'stand'], ['sit', 'liedown'], ['liedown', 'sleep'], ['sleep', 'sit'], ['sleep', 'alert'], ['stand', 'feed'], ['feed', 'stand'], ['stand', 'climb'], ['climb', 'look'], ['climb', 'stand'], ['look', 'reach'], ['reach', 'look'], ['look', 'climb'], ['reach', 'climb']];
  D.MOMENTS = { 'paws in the bin': { states: ['climb', 'look', 'reach'], hours: [[21, 4]], hold_min_s: 1.5 } };
  const ST = { FL: [-0.092, 0.195, 0], FR: [0.092, 0.140, 0], HL: [-0.112, -0.115, 0], HR: [0.116, -0.195, 0] }, W4 = { HL: 0, FL: 0.75, HR: 0.5, FR: 0.25 }, C = Q.cycle, sin = Math.sin, cos = Math.cos, o = Object.assign, SQ = { FL: [-0.080, 0.150, 0], FR: [0.080, 0.150, 0], HL: [-0.105, -0.050, 0], HR: [0.105, -0.050, 0] }, F4 = (a) => ({ FL: a[0], FR: a[1], HL: a[2], HR: a[3] });
  const CURL = { SH: [0.040, 0.095, 0.105], HIP: [0.030, -0.100, 0.115], bend: -0.055, arch: 0.012, tuck: { FL: 1, FR: 1, HL: 1, HR: 1 }, neck: [-0.10, 1.75, 0.9], head: [-0.25, 0.85, 0], shut: true, tail: { el: [-0.25, 0.0], yaw: [1.0, 2.8] } };
  const SITR = { SH: [0, 0.030, 0.290], HIP: [0, -0.085, 0.125], arch: 0.010, feet: { FL: [-0.050, 0.120, 0.095], FR: [0.050, 0.120, 0.095], HL: [-0.110, 0.020, 0], HR: [0.110, 0.020, 0] }, tail: { el: [0.05, 0.80], yaw: [0.5, 1.0] } };
  const TOP = { SH: [0, 0.060, 0.150], HIP: [0, -0.115, 0.190], arch: 0.040, feet: { FL: [-0.085, 0.165, 0], FR: [0.085, 0.165, 0], HL: [-0.110, -0.060, 0], HR: [0.110, -0.060, 0] }, tail: { el: [-0.25, 0.45], yaw: [0.3, 0.6] }, wet: true }, IN = (y, z, w) => ({ feet: { FL: [-0.055 - w, 0.215 + y, -0.120 + z], FR: [0.055 + w, 0.215 - y, -0.120 - z], HL: [-0.110, -0.060, 0], HR: [0.110, -0.060, 0] }, inBin: true });
  D.POSE = {
    stand: [{ feet: ST, neck: [0.30, 0, 1], head: [-0.10, 0, 0], tail: { yaw: [0.45, 0.85] } }, { feet: ST, neck: [0.36, 0.1, 1], head: [-0.08, 0.4, 0], tail: { yaw: [0.35, 1.05] } }],
    walk: C(D, 8, 100, { v: 0.55, duty: 0.56, lift: 0.045, at: W4 }, (p) => ({ sh: [0.012 * sin(p), 0, 0.005 * cos(2 * p)], hip: [-0.014 * sin(p), 0, -0.006 * cos(2 * p)], neck: [0.12 + 0.05 * cos(2 * p), 0.08 * sin(p), 1], head: [-0.16, 0, 0], tail: { el: [-0.35, 0.35], yaw: [0.14 * sin(p), 0.45 * sin(p - 0.7)] } })),
    trot: C(D, 8, 70, { v: 1.40, duty: 0.32, lift: 0.055, at: { HL: 0, FR: 0, HR: 0.5, FL: 0.5 } }, (p) => ({ sh: [0, 0, 0.012 * cos(2 * p - 0.9)], hip: [0, 0, 0.012 * cos(2 * p - 0.4)], neck: [0.16, 0, 1], head: [-0.08, 0, 0], tail: { el: [-0.30, 0.32], yaw: [0.08 * sin(p), 0.30 * sin(p - 0.7)] } })),
    run: C(D, 6, 60, { v: 6.00, duty: 0.10, lift: 0.075, over: 0.085, at: { HL: 0, HR: 0.94, FL: 0.52, FR: 0.44 }, fwdH: 0.03 }, (p) => ({ sh: [0, 0.01 - 0.030 * cos(p - 0.5), 0.012 - 0.018 * cos(p - 0.3)], hip: [0, 0.01 + 0.040 * cos(p - 0.5), 0.004 + 0.020 * cos(p - 0.3)], arch: 0.040 + 0.030 * cos(p - 0.4), neck: [0.12, 0, 1.05], head: [0.0, 0, 0], tail: { el: [-0.15 + 0.2 * sin(p), 0.25 + 0.15 * sin(p - 0.9)], yaw: [0, 0] } })),
    alert: [{ feet: ST, sh: [0, 0, 0.030], neck: [0.85, 0, 1.2], head: [0.02, 0, 0], tail: { yaw: [0.4, 0.7] } }, { feet: ST, sh: [0, 0, 0.034], neck: [0.90, 0.15, 1.22], head: [0.04, -0.45, 0], tail: { yaw: [0.35, 0.5] } }],
    sitdown: [{ feet: { FL: [-0.088, 0.175, 0], FR: [0.088, 0.150, 0], HL: [-0.110, -0.075, 0], HR: [0.110, -0.110, 0] }, SH: [0, 0.110, 0.225], HIP: [0, -0.110, 0.180], neck: [0.40, 0, 1], head: [-0.1, 0, 0], tail: { yaw: [0.5, 1.1] } }, { SH: [0, 0.065, 0.262], HIP: [0, -0.095, 0.145], feet: { FL: [-0.060, 0.140, 0.030], FR: [0.060, 0.130, 0.030], HL: [-0.110, 0.000, 0], HR: [0.110, 0.000, 0] }, neck: [0.55, 0, 1], head: [-0.1, 0, 0], tail: { el: [-0.2, 0.35], yaw: [0.6, 1.4] } }],
    sit: [o({ neck: [0.80, 0, 1], head: [-0.15, 0, 0] }, SITR), o({ neck: [0.80, 0.2, 1], head: [-0.10, 0.55, 0] }, SITR, { tail: { el: [0.05, 0.90], yaw: [0.45, 0.80] } })],
    liedown: [{ SH: [0.010, 0.085, 0.170], HIP: [0.010, -0.100, 0.125], feet: SQ, neck: [0.25, 0.4, 1], head: [-0.1, 0.3, 0], tail: { el: [0.0, 0.6], yaw: [0.6, 1.4] } }, { SH: [0.025, 0.090, 0.120], HIP: [0.020, -0.100, 0.118], bend: -0.030, tuck: { FL: 1, FR: 1, HL: 1, HR: 1 }, neck: [0.10, 1.1, 1], head: [-0.15, 0.6, 0], tail: { el: [-0.3, 0], yaw: [0.9, 2.5] } }],
    sleep: [CURL, o({}, CURL, { arch: 0.032, SH: [0.040, 0.098, 0.113], HIP: [0.030, -0.103, 0.124], tail: { el: [-0.2, 0.12], yaw: [1.0, 2.5] } })],
    feed: [0, 1, 2, 3].map(i => ({ SH: [0, 0.120, 0.165], HIP: [0, -0.115, 0.195], arch: 0.045, feet: F4([[-0.060 - [0, 0.03, 0.01, 0][i], 0.215 + [0, 0.035, 0.01, -0.03][i], 0], [0.060 + [0.01, 0, 0.03, 0.02][i], 0.215 + [0.02, -0.03, 0.01, 0.035][i], 0], [-0.112, -0.100, 0], [0.112, -0.120, 0]]), neck: [0.05, [0, 0.12, 0, -0.12][i], 1], head: [-0.45 + 0.08 * (i & 1), [0, 0.12, 0.3, -0.25][i], 0], tail: { yaw: [0.45, 0.80 + 0.12 * i] } })),
    climb: [{ SH: [0, 0.050, 0.310], HIP: [0, -0.050, 0.150], arch: 0.005, feet: F4([[-0.080, 0.170, 0.420], [0.080, 0.170, 0.400], [-0.105, -0.030, 0], [0.105, -0.050, 0]]), neck: [1.1, 0, 1], head: [0.35, 0, 0], tail: { el: [0.2, 1.2], yaw: [-0.2, 0.4] } }, { SH: [0, 0.060, 0.430], HIP: [0, -0.005, 0.240], arch: 0.004, feet: F4([[-0.080, 0.180, 0.570], [0.080, 0.180, 0.500], [-0.105, 0.070, 0.050], [0.105, 0.020, 0]]), neck: [1.2, 0, 1], head: [0.35, 0, 0], tail: { el: [0, 0.9], yaw: [-0.5, -0.7] } },
      { SH: [0, 0.075, 0.650], HIP: [0, 0.030, 0.450], arch: 0.004, feet: F4([[-0.080, 0.190, 0.800], [0.080, 0.190, 0.720], [-0.105, 0.110, 0.260], [0.105, 0.110, 0.340]]), neck: [1.2, 0, 1], head: [0.35, 0, 0], tail: { el: [0.2, 0.9], yaw: [-0.5, -0.7] } }, { SH: [0, 0.080, 0.870], HIP: [0, 0.030, 0.670], arch: 0.004, feet: F4([[-0.080, 0.200, 1.000], [0.080, 0.200, 0.990], [-0.105, 0.110, 0.540], [0.105, 0.110, 0.470]]), neck: [1.1, 0, 1], head: [0.20, 0, 0], tail: { el: [0.2, 0.6], yaw: [0.45, 0.65] } },
      { SH: [0, 0.075, 1.080], HIP: [0, -0.040, 0.930], arch: 0.020, feet: F4([[-0.085, 0.180, 1.020], [0.085, 0.180, 1.020], [-0.105, 0.090, 0.840], [0.105, 0.090, 0.760]]), neck: [0.7, 0, 1], head: [0.0, 0, 0], tail: { el: [0.2, 0.9], yaw: [-0.2, 0.4] } }, { SH: [0, 0.060, 1.180], HIP: [0, -0.110, 1.190], arch: 0.035, feet: F4([[-0.085, 0.165, 1.020], [0.085, 0.165, 1.020], [-0.110, -0.060, 1.020], [0.110, -0.060, 1.020]]), neck: [0.4, 0, 1], head: [-0.1, 0, 0], tail: { el: [-0.25, 0.4], yaw: [0.5, 0.7] } }].map(p => o({ wet: true }, p)),
    look: [o({ neck: [0.62, 0.25, 1.05], head: [-0.05, 0.60, 0] }, TOP), o({ neck: [0.62, -0.25, 1.05], head: [-0.05, -0.60, 0] }, TOP, { tail: { el: [-0.25, 0.55], yaw: [0.5, 0.9] } })],
    reach: [0, 1, 2, 3, 4, 5, 6, 7].map(i => { const d = [0.5, 1, 1, 1, 1, 0.85, 0.7, 0.2][i], a = i * Math.PI / 2; return o({}, TOP, IN(0.025 * sin(a), 0.030 * cos(a), 0.012 * (i & 1)), { SH: [0.014 * sin(a), 0.060 + 0.030 * d, 0.150 - 0.035 * d], HIP: [0, -0.110, 0.195], neck: [0.30 - 0.45 * d, [0, 0.10, 0, -0.10, 0, 0.12, 0.2, 0.3][i], 0.95], head: [-0.15 - 0.20 * d, [0, 0.10, 0.2, -0.10, -0.2, 0.45, 0.5, 0.6][i], 0.12 * sin(a)], tail: { el: [-0.25, 0.45 + 0.12 * sin(a)], yaw: [0.3 + 0.1 * cos(a), 0.6 + 0.35 * sin(a)] } }); }),
  };
  /* arms in the bin: whatever is below the edge ahead of it is behind the bin's front */
  D.extra = (q, p) => { if (!p.inBin) return; for (const g of q.Q) if (g.leg && g.leg[0] === 'F') { const m = g.mat; g.mat = (h) => h.p[2] < -0.012 ? null : typeof m === 'function' ? m(h) : m; } };
  root.RaccoonIso = Q.animal(D);
})(globalThis);
