/* Hidden Harbours: HARBOUR PORPOISE rig (Phocoena phocoena). Global HarbourPorpoiseIso. Load mammalCore.js first.
   1.6 m nose to fluke notch. Small, dark, blunt: no beak. A low triangular fin just behind the middle.
   It never leaps: one forward roll along one arch, nose, fin, tail stock, and gone. It leaves no blow. */
(function (root) {
  'use strict';
  const C = root.MammalCore, I = Infinity;
  const BODY = { length_m: 1.6, girth_r_m: 0.18, fin_h_m: 0.17, fin_at: 0.55, fluke_w_m: 0.44, draft_m: 0.32 };
  // y from the nose: nose +0.72, fluke notch -0.88. The pivot is under the fattest part.
  const bones = [
    { name: 'chest', parent: null, at: [0, 0.10, 0], span: [-0.14, 0.34], fade: 0.10 },
    { name: 'head', parent: 'chest', at: [0, 0.34, 0], span: [0.34, I], end: 0.72, fade: 0.10 },
    { name: 'loin', parent: 'chest', at: [0, -0.14, 0], span: [-0.42, -0.14], fade: 0.10 },
    { name: 'stock', parent: 'loin', at: [0, -0.42, 0], span: [-0.70, -0.42], fade: 0.09 },
    { name: 'fluke', parent: 'stock', at: [0, -0.72, 0], span: [-I, -0.70], end: -0.88, fade: 0.05 },
    { name: 'flipperL', parent: 'chest', at: [-0.13, 0.36, -0.08] }, { name: 'flipperR', parent: 'chest', at: [0.13, 0.36, -0.08] },
  ];
  const spine = ['chest', 'head', 'loin', 'stock', 'fluke'];
  const shells = () => {
    const flip = [{ a: [0.12, 0.42, -0.07], b: [0.12, 0.31, -0.08], t: 0.016 }, { a: [0.21, 0.34, -0.12], b: [0.20, 0.24, -0.12], t: 0.012 }, { a: [0.27, 0.22, -0.15], b: [0.26, 0.19, -0.15], t: 0.005 }];
    const fl = [{ a: [0.0, -0.68, 0], b: [0.0, -0.87, 0], t: 0.020 }, { a: [0.10, -0.74, 0], b: [0.10, -0.90, 0], t: 0.013 }, { a: [0.23, -0.90, 0], b: [0.23, -0.955, 0], t: 0.004 }];
    return [
      C.loft('body', [[-0.86, 0, 0.012, 0.020, 0.020], [-0.78, 0, 0.020, 0.036, 0.036], [-0.62, 0.0, 0.040, 0.066, 0.066], [-0.42, 0.0, 0.085, 0.108, 0.105], [-0.20, 0.0, 0.135, 0.150, 0.148], [0.05, 0, 0.170, 0.178, 0.178], [0.28, 0, 0.162, 0.168, 0.168], [0.48, -0.005, 0.120, 0.135, 0.130], [0.62, -0.015, 0.075, 0.092, 0.085], [0.69, -0.022, 0.042, 0.050, 0.046], [0.72, -0.025, 0.002, 0.002, 0.002]], 40, 24),
      C.fin('dorsal', [{ a: [0, 0.03, 0.15], b: [0, -0.29, 0.12], t: 0.022 }, { a: [0, -0.09, 0.255], b: [0, -0.28, 0.225], t: 0.014 }, { a: [0, -0.215, 0.335], b: [0, -0.275, 0.325], t: 0.006 }], [1, 0, 0], 8),
      C.fin('flipper', flip, [0.3, 0, 1], 6, { bone: 'flipperR' }), C.fin('flipper', C.mirrorX(flip), [-0.3, 0, 1], 6, { bone: 'flipperL' }),
      C.fin('flukes', fl, [0, 0, 1], 6, { bone: 'fluke' }), C.fin('flukes', C.mirrorX(fl), [0, 0, 1], 6, { bone: 'fluke' }),
    ];
  };
  // dark cape, a soft grey flank low down, white belly. The cape's edge dips behind the head.
  const paint = (part, r) => {
    if (part !== 'body') return 'fin';
    const y = r[1], z = r[2], cape = C.lerp(0.00, 0.035, C.smooth(-0.1, 0.45, y)) - 0.05 * C.smooth(0.52, 0.70, y);
    if (z > cape) return 'back'; if (z > cape - 0.055 && y > -0.45) return 'flank'; return y < -0.52 ? 'back' : 'belly';
  };
  const coats = { wet: {
    back: { ramp: ['#141c24', '#1e2932', '#2b3843', '#40515e', '#7d939f', '#bccbd1'], sheen: [0.875, 0.985] },
    fin: { ramp: ['#1b252e', '#2b3843', '#40515e', '#667c89'], steps: [-0.35, 0.0, 0.50] },
    flank: { ramp: ['#2b3740', '#43525c', '#5b6c76', '#74868f', '#8c9da4'] },
    belly: { ramp: ['#5d6d74', '#8b999e', '#b4bfc0', '#cfd7d6', '#dfe5e3'] },
    eye: { ramp: ['#0b1014'] } } };

  /* ---- movements ---- */
  const V = 1.75, U = (n, f) => Array.from({ length: n }, (_, i) => f(i, n));
  // the arch of the roll: the path runs level at a depth, over one hump, and level again
  const arch = (depth, top, half) => (X) => { const u = Math.min(1, Math.abs(X) / half), c = 0.5 + 0.5 * Math.cos(Math.PI * u); return -depth + (depth + top) * c; };
  const beat = (i, n, a) => { const p = i / n * 2 * Math.PI; return { loin: { pitch: a * 0.35 * Math.sin(p) }, stock: { pitch: a * 0.8 * Math.sin(p - 0.7) }, fluke: { pitch: a * Math.sin(p - 1.5) } }; };
  const fl = (p) => ({ flipperL: { pitch: p || 0, roll: 0 }, flipperR: { pitch: p || 0, roll: 0 } });
  const roll = arch(0.62, 0.005, 1.25), RN = 8, RMS = 175;
  const rollAt = (i) => -1.12 + (i + 0.5) / RN * 2.24;                                // metres of arch behind the pivot in frame i
  const down = (X) => X < 0 ? roll(X) : 0.005 - 0.55 * X * X;                          // the last roll goes over and keeps going down
  const anims = {
    travel: { ms: 140, loop: true, frames: U(6, (i, n) => Object.assign({ at: [0, 0, -0.62] }, beat(i, n, 0.30), fl(-0.1))) },
    roll: { ms: RMS, frames: U(RN, (i) => C.along(bones, spine, roll, rollAt(i), fl(-0.25))) },
    dive: { ms: RMS, frames: U(RN, (i) => C.along(bones, spine, down, rollAt(i) + 0.1, fl(-0.25))) },
    veer_left: { ms: 160, frames: U(4, (i) => Object.assign({ at: [0, 0, -0.62 - 0.12 * i] }, turn(i, 1))) },
    veer_right: { ms: 160, frames: U(4, (i) => Object.assign({ at: [0, 0, -0.62 - 0.12 * i] }, turn(i, -1))) },
  };
  function turn(i, s) { const a = [0.35, 1, 1, 0.45][i]; return { chest: { roll: -s * 0.55 * a, pitch: -0.10 * a }, head: { yaw: s * 0.32 * a }, loin: { yaw: -s * 0.26 * a }, stock: { yaw: -s * 0.24 * a, pitch: 0.15 * a }, fluke: { yaw: -s * 0.12 * a, pitch: 0.2 * a } }; }

  root.HarbourPorpoiseIso = C.makeRig({ id: 'wildlife.harbour_porpoise', label: 'HARBOUR PORPOISE', body: BODY, bones, spine, shells, paint, coats, coat: 'wet', fallback: 'back', steps: [-0.25, 0.20, 0.62], edge: 0.16,
    anims, marks: [{ at: [0.098, 0.555, -0.035], n: [1, 0.25, 0.1], mat: 'eye' }, { at: [-0.098, 0.555, -0.035], n: [-1, 0.25, 0.1], mat: 'eye' }],
    anchors: { fin_foot: { at: [0, -0.13, 0.15] }, fin_tip: { at: [0, -0.24, 0.33] }, blowhole: { at: [0, 0.52, 0.125] }, nose: { at: [0, 0.72, -0.025] }, flukes: { at: [0, -0.88, 0], bone: 'fluke' } },
    speed: V });
  root.HarbourPorpoiseIso.PATH = { rollAt, arch: roll, speed: V };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.HarbourPorpoiseIso;
})(typeof globalThis !== 'undefined' ? globalThis : this);
