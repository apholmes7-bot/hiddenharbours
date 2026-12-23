/* Hidden Harbours: RACCOON (Procyon lotor).  0.80 m with its tail.
   What it is known by: the round high back, the black mask on a pale face, the ringed tail. */
(function (root) {
  const Q = root.Quadruped;
  const MATS = {
    coat: ['#37353a', '#4b494d', '#656265', '#807c7c', '#9b9692'],
    pale: ['#7c776f', '#9b958b', '#bbb5a9', '#d2cdc1', '#e4e0d5'],
    mask: ['#151417', '#1c1b1e', '#252326', '#2f2d30', '#3b383b'],
    ring: ['#1a191c', '#232124', '#2c2a2d', '#373437', '#434042'],
    paw: ['#211f21', '#2b292a', '#363334', '#433f3f', '#514c4b'],
    dark: ['#121113', '#19181a', '#201e20', '#282628', '#312e30'],
  };
  const BODY = { label: 'Raccoon', length_m: 0.80, total_m: 0.80, height_m: 0.30, side_px: [26, 26], mass_kg: 8, width_m: 0.24,
    sh: [0.150, 0.190], hip: [-0.120, 0.225], chest: 0.094, waist: 0.112, haunch: 0.118, wide: 0.98, arch: 0.035, breast: [0.02, 0.070], rump: [0.03, 0.080],
    neckAt: [0.03, 0.010], neck: 0.085, neckR: [0.078, 0.062], headR: 0.068, headW: 1.25, skull: [0.40, 0.80], muz: [0.125, 0.036, 0.018, 0.30], nose: 0.018, cheek: [0.060, 0.000, -0.012, 0.036],
    ear: { at: [0.056, -0.020, 0.036], len: 0.048, r: [0.028, 0.020], out: 0.30, back: 0.10, thin: 0.7 }, eye: [0.034, 0.062, 0.010, 0.7, 0.75],
    rest: { F: [0.076, 0.170], H: [0.088, -0.135] },
    fore: { at: [0.00, 0.058, -0.030], up: 0.095, lo: 0.110, r: [0.046, 0.034, 0.024], pawR: 0.023, paw: 0.034 },
    hind: { at: [0.00, 0.064, -0.050], up: 0.100, lo: 0.095, meta: 0.070, hockA: 0.75, hockK: 1.5, r: [0.066, 0.044, 0.028, 0.025], pawR: 0.024, paw: 0.034 },
    tail: { at: [0.06, -0.010], len: 0.35, r: [0.044, 0.056, 0.060, 0.056, 0.050, 0.026], el: [-0.75, -0.10] } };
  const face = (h) => h.y > 0.016 && h.y < 0.094 && h.z > -0.022 && h.z < 0.020 + Math.abs(h.x) * 0.1 && !(h.y > 0.066 && Math.abs(h.x) < 0.012) ? 'mask' : h.y > 0.006 || h.z < -0.02 ? 'pale' : 'coat';
  const matOf = {
    trunk: 'coat', neck: 'coat',
    head: face, cheek: face, muzzle: face, ear: (e) => e.t > 0.35 || e.front ? 'pale' : 'coat',
    fore: (k) => k < 1 ? 'coat' : 'paw', hind: (k) => k < 2 ? 'coat' : 'paw', tail: (t) => Math.floor(Math.min(0.99, t) * 5) % 2 === 0 ? 'ring' : 'pale' };
  const D = { W: 64, H: 64, pivot: [32, 46], BODY, MATS, matOf, EYE: '#0d0c0e' };
  D.ANIMS = { stand: { n: 2, ms: 640 } }; D.AORDER = ['stand'];
  const ST = { FL: [-0.092, 0.195, 0], FR: [0.092, 0.140, 0], HL: [-0.112, -0.115, 0], HR: [0.116, -0.195, 0] };
  D.POSE = { stand: [{ feet: ST, neck: [0.30, 0, 1], head: [-0.10, 0, 0], tail: { yaw: [0.45, 0.85] } }, { feet: ST, neck: [0.36, 0.1, 1], head: [-0.08, 0.4, 0], tail: { yaw: [0.35, 1.05] } }] };
  root.RaccoonIso = Q.animal(D);
})(globalThis);
