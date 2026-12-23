/* Hidden Harbours: EASTERN COYOTE (Canis latrans).  1.2 m nose to the tip of its hanging tail, 0.55 m at the shoulder.
   What it is known by: long legs, grey-brown coat, the tail carried low with a dark tip. */
(function (root) {
  const Q = root.Quadruped;
  const MATS = {
    coat: ['#4c453c', '#655b4e', '#857866', '#9f917b', '#b7a98f'],
    saddle: ['#37332f', '#49443d', '#5f584e', '#756c5f', '#8b8171'],
    tan: ['#604a34', '#7b6044', '#9c7d59', '#b5966e', '#caad85'],
    cream: ['#80745f', '#9d9079', '#bdb096', '#d2c7ae', '#e2d9c4'],
    dark: ['#1d1a18', '#25211e', '#2e2925', '#38322d', '#433c36'],
  };
  const BODY = { label: 'Coyote', length_m: 1.20, total_m: 1.20, height_m: 0.55, side_px: [38, 38], mass_kg: 16, width_m: 0.20,
    sh: [0.185, 0.470], hip: [-0.250, 0.465], chest: 0.112, waist: 0.080, haunch: 0.094, wide: 0.84, arch: 0.0, breast: [0.055, 0.084], rump: [0.05, 0.062],
    neckAt: [0.045, 0.035], neck: 0.180, neckR: [0.092, 0.066], headR: 0.070, headW: 1.12, skull: [0.55, 0.80], muz: [0.190, 0.038, 0.022, 0.30], nose: 0.020, cheek: [0.048, 0.010, -0.026, 0.038],
    ear: { at: [0.046, -0.014, 0.042], len: 0.105, r: [0.044, 0.013], out: 0.24, back: 0.14, thin: 0.8 }, eye: [0.040, 0.066, 0.020, 0.75, 0.7],
    rest: { F: [0.080, 0.200], H: [0.086, -0.290] },
    fore: { at: [0.00, 0.060, -0.050], up: 0.200, lo: 0.225, r: [0.050, 0.032, 0.0235], pawR: 0.025, paw: 0.032 },
    hind: { at: [0.00, 0.056, -0.030], up: 0.180, lo: 0.185, meta: 0.140, hockA: 1.32, hockK: 1.6, r: [0.070, 0.040, 0.025, 0.0225], pawR: 0.025, paw: 0.032 },
    tail: { at: [0.06, 0.020], len: 0.37, r: [0.034, 0.048, 0.056, 0.050, 0.020], el: [-1.15, -0.95] } };
  const matOf = {
    trunk: (h) => h.n[2] < -0.60 ? 'cream' : h.p[2] > 0.485 && Math.abs(h.p[0]) < 0.058 ? 'saddle' : 'coat', breast: (h) => h.n[2] < 0.05 && h.n[1] > 0.2 ? 'cream' : 'coat', rump: 'coat',
    neck: (h) => h.n[2] < -0.15 && h.n[1] > 0.1 ? 'cream' : 'coat', head: (h) => h.z < -0.022 ? 'cream' : 'coat', cheek: (h) => h.z < -0.006 ? 'cream' : 'coat',
    muzzle: (h) => h.z < -0.024 ? 'cream' : 'tan', ear: (e) => e.front ? 'cream' : 'tan',
    fore: () => 'tan', hind: (k) => k === 0 ? 'coat' : 'tan', tail: (t) => t > 0.76 ? 'dark' : t < 0.12 ? 'coat' : 'coat' };
  const D = { W: 64, H: 64, pivot: [32, 46], BODY, MATS, matOf, EYE: '#191410' };
  D.ANIMS = { stand: { n: 2, ms: 700 } }; D.AORDER = ['stand'];
  const ST = { FL: [-0.084, 0.240, 0], FR: [0.084, 0.150, 0], HL: [-0.092, -0.240, 0], HR: [0.096, -0.360, 0] };
  D.POSE = { stand: [{ feet: ST, neck: [0.55, 0, 1], head: [-0.05, 0, 0], tail: { el: [-1.2, -1.0], yaw: [0.5, 0.8] } }, { feet: ST, neck: [0.50, 0.1, 1], head: [-0.05, 0.45, 0], tail: { el: [-1.2, -1.0], yaw: [0.4, 1.1] } }] };
  root.CoyoteIso = Q.animal(D);
})(globalThis);
