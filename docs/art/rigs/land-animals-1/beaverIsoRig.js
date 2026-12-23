/* Hidden Harbours: BEAVER (Castor canadensis).  1.0 m with its tail.
   What it is known by: a low brown loaf with a broad flat dark tail; in the water a head, a strip of back and a wake. */
(function (root) {
  const Q = root.Quadruped;
  const MATS = {
    coat: ['#33231a', '#483224', '#624532', '#7c5a42', '#957156'],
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
  const D = { W: 64, H: 64, pivot: [32, 46], BODY, MATS, matOf, EYE: '#0f0c0b' };
  D.ANIMS = { stand: { n: 2, ms: 700 } }; D.AORDER = ['stand'];
  D.POSE = { stand: [{ neck: [0.20, 0, 1], head: [-0.10, 0, 0], tail: { yaw: [0.10, 0.25] } }, { neck: [0.28, 0.1, 1], head: [-0.05, 0.4, 0], tail: { yaw: [0.0, -0.2] } }] };
  root.BeaverIso = Q.animal(D);
})(globalThis);
