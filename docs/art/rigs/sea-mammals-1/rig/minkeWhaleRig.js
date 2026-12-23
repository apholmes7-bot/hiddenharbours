/* Hidden Harbours: MINKE WHALE rig (Balaenoptera acutorostrata). Global MinkeWhaleIso.
   Load mammalCore.js and cetaceanKit.js first. 8 m nose to fluke notch. A sharp pointed snout that breaks the
   water first, a hooked fin two thirds back, a white band across the flipper. It never shows its tail. */
(function (root) {
  'use strict';
  const C = root.MammalCore, K = root.CetaceanKit;
  const BODY = { length_m: 8, girth_r_m: 0.80, fin_h_m: 0.40, flipper_m: 1.2, fluke_w_m: 2.1 };
  const bones = K.skeleton({ yHead: 1.9, yLoin: -0.8, yStock: -2.6, yFluke: -3.85, nose: 3.7, notch: -4.3, chestY: 0.3, fade: 0.5, flipper: [0.56, 1.55, -0.34] });
  const S = K.spine;
  const shells = () => {
    const flip = [{ a: [0.50, 1.80, -0.32], b: [0.50, 1.42, -0.36], t: 0.07 }, { a: [0.85, 1.55, -0.50], b: [0.80, 1.18, -0.52], t: 0.055 }, { a: [1.15, 1.15, -0.62], b: [1.08, 0.90, -0.63], t: 0.035 }, { a: [1.32, 0.74, -0.68], b: [1.28, 0.68, -0.68], t: 0.010 }];
    const fl = [{ a: [0, -3.62, 0], b: [0, -4.28, 0], t: 0.075 }, { a: [0.35, -3.78, 0], b: [0.33, -4.40, 0], t: 0.055 }, { a: [0.75, -4.08, 0], b: [0.72, -4.46, 0], t: 0.030 }, { a: [1.05, -4.42, 0], b: [1.04, -4.52, 0], t: 0.008 }];
    return [
      C.loft('body', [[-4.2, 0, 0.03, 0.05, 0.05], [-3.9, 0, 0.07, 0.14, 0.14], [-3.2, 0, 0.17, 0.30, 0.28], [-2.2, 0, 0.36, 0.48, 0.46], [-1.0, 0, 0.62, 0.66, 0.66], [0.2, 0, 0.77, 0.74, 0.80], [1.2, 0, 0.77, 0.70, 0.80], [2.0, -0.02, 0.66, 0.56, 0.70], [2.7, -0.06, 0.47, 0.38, 0.54], [3.25, -0.10, 0.27, 0.22, 0.34], [3.55, -0.12, 0.12, 0.11, 0.17], [3.7, -0.13, 0.01, 0.01, 0.01]], 54, 28),
      C.loft('ridge', [[1.5, 0.52, 0.01, 0.01, 0.01], [2.2, 0.44, 0.06, 0.08, 0.2], [3.0, 0.22, 0.05, 0.07, 0.2], [3.5, 0.02, 0.01, 0.01, 0.01]], 12, 10),
      C.fin('dorsal', [{ a: [0, -1.05, 0.62], b: [0, -1.78, 0.50], t: 0.055 }, { a: [0, -1.36, 0.86], b: [0, -1.80, 0.72], t: 0.040 }, { a: [0, -1.68, 1.02], b: [0, -1.90, 0.94], t: 0.022 }, { a: [0, -1.94, 1.06], b: [0, -2.00, 1.04], t: 0.008 }], [1, 0, 0], 8),
      C.fin('flipper', flip, [0.3, 0, 1], 8, { bone: 'flipperR' }), C.fin('flipper', C.mirrorX(flip), [-0.3, 0, 1], 8, { bone: 'flipperL' }),
      C.fin('flukes', fl, [0, 0, 1], 9, { bone: 'fluke' }), C.fin('flukes', C.mirrorX(fl), [0, 0, 1], 9, { bone: 'fluke' }),
    ];
  };
  function paint(part, r) {
    const [x, y, z] = r, X = Math.abs(x);
    if (part === 'flipper') return X > 0.72 && X < 1.02 ? 'white' : 'fin';
    if (part === 'body') { if (z < -0.20 - 0.10 * C.smooth(1.6, 3.2, y) && y > -3.0) return 'belly'; const sweep = Math.abs(y - (0.9 + 1.1 * (z + 0.25))); if (z < 0.20 && z > -0.26 && sweep < 0.34 && y < 1.6) return 'flank'; return 'back'; }
    return part === 'ridge' ? 'back' : 'fin';
  }
  const coats = { wet: {
    back: { ramp: ['#141b22', '#1f2a33', '#2c3843', '#3d4c57', '#6b808b', '#abbcc3'], sheen: [0.915, 0.990] },
    fin: { ramp: ['#18212a', '#273440', '#394a57', '#546773'], steps: [-0.35, 0.05, 0.60] },
    flank: { ramp: ['#25313a', '#394751', '#4d5d67', '#64757f'] },
    white: { ramp: ['#8fa1a7', '#b7c5c7', '#d9e2e1', '#ebf0ee'], steps: [-0.35, 0.05, 0.55] },
    belly: { ramp: ['#59686f', '#86959a', '#b2bdbe', '#d0d8d7'] }, eye: { ramp: ['#0a0e12'] } } };

  const V = 2.0, DEPTH = 1.9, roll = K.arch(DEPTH, 0.20, 5.6), last = K.over(DEPTH, 0.02, 5.6, 0.11, 1.3);
  const fp = (a, b) => ({ flipperL: { pitch: a, yaw: -b }, flipperR: { pitch: a, yaw: b } });
  const RISE = [-4.6, 5, 200], ROLL = [-2.6, 10, 250], ARCH = [-2.0, 10, 250];
  const sAt = (q, i) => q[0] + V * q[2] / 1000 * (i + 0.5);
  // the snout comes out first and pointing up a little, before the arch takes the back
  const nod = (p, a) => { p.head = Object.assign({}, p.head, { pitch: p.head.pitch + a }); return p; };
  const anims = {
    travel: { ms: 300, loop: true, frames: K.N(8, (i, n) => Object.assign({ at: [0, 0, -DEPTH] }, K.beat(i, n, 0.20), fp(-0.1, 0.1))) },
    rise: { ms: RISE[2], frames: K.N(RISE[1], (i) => nod(C.along(bones, S, roll, sAt(RISE, i), fp(-0.1, 0.1)), [0.02, 0.09, 0.15, 0.14, 0.08][i])) },
    roll: { ms: ROLL[2], frames: K.N(ROLL[1], (i) => nod(C.along(bones, S, roll, sAt(ROLL, i), fp(-0.1, 0.1)), Math.max(0, 0.05 - 0.02 * i))) },
    arch: { ms: ARCH[2], frames: K.N(ARCH[1], (i) => C.along(bones, S, last, sAt(ARCH, i), fp(-0.1, 0.1))) },
    dive: { ms: 300, frames: K.N(6, (i) => Object.assign(K.deg({ at: [0, 0, -DEPTH - 0.45 * i], chest: -14 - 2 * i, head: -4, loin: 4, stock: 5, fluke: [-10, 2, 10, 2, -8, 0][i] }), fp(-0.1, 0.1))) },
    veer_left: { ms: 340, frames: K.N(4, (i) => Object.assign({ at: [0, 0, -DEPTH - 0.25 * i] }, K.turn(i, 1), fp(0, 0))) },
    veer_right: { ms: 340, frames: K.N(4, (i) => Object.assign({ at: [0, 0, -DEPTH - 0.25 * i] }, K.turn(i, -1), fp(0, 0))) },
  };
  root.MinkeWhaleIso = C.makeRig({ id: 'wildlife.minke_whale', label: 'MINKE WHALE', body: BODY, bones, spine: S, shells, paint, coats, coat: 'wet', fallback: 'back', steps: [-0.25, 0.15, 0.58], edge: 0.35, anims,
    marks: [{ at: [0.44, 2.72, -0.16], n: [1, 0.35, 0.1], mat: 'eye', size: [1, 1] }, { at: [-0.44, 2.72, -0.16], n: [-1, 0.35, 0.1], mat: 'eye', size: [1, 1] }],
    anchors: { fin_foot: { at: [0, -1.42, 0.60] }, blowhole: { at: [0, 2.45, 0.42] }, nose: { at: [0, 3.7, -0.13] }, flukes: { at: [0, -4.28, 0], bone: 'fluke' } } });
  root.MinkeWhaleIso.PATH = { V, rise: RISE, roll: ROLL, arch: ARCH, depth: DEPTH };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.MinkeWhaleIso;
})(typeof globalThis !== 'undefined' ? globalThis : this);
