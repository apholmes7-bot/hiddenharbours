/* Hidden Harbours: LONG-FINNED PILOT WHALE rig (Globicephala melas). Global PilotWhaleIso.
   Load mammalCore.js and cetaceanKit.js first. 5 m nose to fluke notch. A round bulb of a head, a broad low
   hooked fin set FAR forward, a pale saddle behind it. Always in a family, often resting at the surface. */
(function (root) {
  'use strict';
  const C = root.MammalCore, K = root.CetaceanKit;
  const BODY = { length_m: 5, girth_r_m: 0.50, fin_h_m: 0.42, flipper_m: 1.0, fluke_w_m: 1.25 };
  const bones = K.skeleton({ yHead: 1.45, yLoin: -0.35, yStock: -1.55, yFluke: -2.40, nose: 2.3, notch: -2.7, chestY: 0.35, fade: 0.32, flipper: [0.36, 1.15, -0.26] });
  const S = K.spine;
  const shells = () => {
    const flip = [{ a: [0.32, 1.32, -0.24], b: [0.32, 1.02, -0.27], t: 0.050 }, { a: [0.62, 1.10, -0.40], b: [0.55, 0.84, -0.42], t: 0.040 }, { a: [0.84, 0.66, -0.50], b: [0.74, 0.52, -0.51], t: 0.026 }, { a: [0.90, 0.20, -0.55], b: [0.87, 0.16, -0.55], t: 0.008 }];
    const fl = [{ a: [0, -2.26, 0], b: [0, -2.68, 0], t: 0.050 }, { a: [0.22, -2.38, 0], b: [0.20, -2.80, 0], t: 0.036 }, { a: [0.45, -2.58, 0], b: [0.43, -2.84, 0], t: 0.020 }, { a: [0.62, -2.82, 0], b: [0.61, -2.90, 0], t: 0.007 }];
    return [
      C.loft('body', [[-2.62, 0, 0.02, 0.035, 0.035], [-2.4, 0, 0.05, 0.10, 0.10], [-1.9, 0, 0.12, 0.20, 0.19], [-1.2, 0, 0.26, 0.33, 0.32], [-0.4, 0, 0.42, 0.44, 0.45], [0.4, 0, 0.49, 0.49, 0.52], [1.1, 0, 0.47, 0.46, 0.50], [1.6, 0.02, 0.40, 0.42, 0.43], [1.95, 0.06, 0.335, 0.375, 0.36], [2.15, 0.07, 0.265, 0.300, 0.29], [2.26, 0.07, 0.160, 0.185, 0.19], [2.3, 0.06, 0.01, 0.01, 0.01]], 54, 28),
      C.fin('dorsal', [{ a: [0, 1.00, 0.42], b: [0, -0.10, 0.42], t: 0.060 }, { a: [0, 0.66, 0.66], b: [0, -0.04, 0.58], t: 0.050 }, { a: [0, 0.32, 0.83], b: [0, -0.10, 0.72], t: 0.036 }, { a: [0, -0.04, 0.89], b: [0, -0.24, 0.83], t: 0.020 }, { a: [0, -0.28, 0.86], b: [0, -0.33, 0.84], t: 0.008 }], [1, 0, 0], 10),
      C.fin('flipper', flip, [0.4, 0, 1], 9, { bone: 'flipperR' }), C.fin('flipper', C.mirrorX(flip), [-0.4, 0, 1], 9, { bone: 'flipperL' }),
      C.fin('flukes', fl, [0, 0, 1], 8, { bone: 'fluke' }), C.fin('flukes', C.mirrorX(fl), [0, 0, 1], 8, { bone: 'fluke' }),
    ];
  };
  function paint(part, r) {
    const [x, y, z] = r;
    if (part === 'body') { if (z < -0.32 && y > -0.8 && y < 1.7) return 'throat'; if (z > 0.10 && y < -0.20 - 0.55 * Math.abs(x) && y > -1.02 + 0.9 * Math.abs(x)) return 'saddle'; return 'back'; }
    return part === 'dorsal' ? 'fin' : 'fin';
  }
  const coats = { wet: {
    back: { ramp: ['#0f1418', '#181f25', '#232c33', '#313d46', '#5f727d', '#a2b4bb'], sheen: [0.915, 0.990] },
    fin: { ramp: ['#12181d', '#202930', '#303c45', '#4a5a65'], steps: [-0.35, 0.05, 0.60] },
    saddle: { ramp: ['#1b2329', '#28323a', '#38454d', '#48565f', '#74858e', '#a9babf'], sheen: [0.915, 0.990] },
    throat: { ramp: ['#1f272d', '#39444b', '#57646b', '#6f7c82'] }, eye: { ramp: ['#060a0d'] } } };

  const V = 1.8, DEPTH = 1.5, roll = K.arch(DEPTH, 0.10, 3.7), last = K.over(DEPTH, 0.0, 3.7, 0.16, 1.1);
  const fp = (a, b, c) => ({ flipperL: { pitch: a, yaw: -b, roll: -(c || 0) }, flipperR: { pitch: a, yaw: b, roll: c || 0 } });
  const ROLL = [-2.35, 12, 208], DIVE = [-1.9, 10, 208];
  const sAt = (q, i) => q[0] + V * q[2] / 1000 * (i + 0.5);
  // resting level at the surface: the round forehead, the back and the whole fin stay out, bobbing
  const log = (i, n) => { const p = i / n * 2 * Math.PI; return Object.assign(K.deg({ at: [0, 0, -0.16 + 0.035 * Math.sin(p)], chest: 1.2 * Math.sin(p - 0.8), head: 3, loin: 4, stock: 7, fluke: 6 + 3 * Math.sin(p) }), fp(-0.1, 0.25, 0.1)); };
  const spy = [[34, -1.35], [62, -1.55], [82, -1.35], [88, -1.12], [88, -1.08], [86, -1.12], [88, -1.10], [86, -1.45], [80, -2.05], [70, -2.75]];
  const anims = {
    travel: { ms: 220, loop: true, frames: K.N(8, (i, n) => Object.assign({ at: [0, 0, -DEPTH] }, K.beat(i, n, 0.24), fp(-0.1, 0.1))) },
    roll: { ms: ROLL[2], frames: K.N(ROLL[1], (i) => C.along(bones, S, roll, sAt(ROLL, i), fp(-0.15, 0.1))) },
    log: { ms: 600, loop: true, frames: K.N(4, log) },
    spyhop: { ms: 500, frames: spy.map((q, i) => Object.assign(K.deg({ at: [0, 0, q[1]], chest: q[0], head: -2, loin: 3, stock: 4, fluke: [10, -6, 6, -4, 4, -4, 4, 6, 6, 6][i] }), fp(0, 0.5, 0.35))) },
    dive: { ms: DIVE[2], frames: K.N(DIVE[1], (i) => C.along(bones, S, last, sAt(DIVE, i), fp(-0.15, 0.1))) },
    veer_left: { ms: 280, frames: K.N(4, (i) => Object.assign({ at: [0, 0, -DEPTH - 0.2 * i] }, K.turn(i, 1, 1.15), fp(0, 0))) },
    veer_right: { ms: 280, frames: K.N(4, (i) => Object.assign({ at: [0, 0, -DEPTH - 0.2 * i] }, K.turn(i, -1, 1.15), fp(0, 0))) },
  };
  root.PilotWhaleIso = C.makeRig({ id: 'wildlife.long_finned_pilot_whale', label: 'LONG-FINNED PILOT WHALE', body: BODY, bones, spine: S, shells, paint, coats, coat: 'wet', fallback: 'back', steps: [-0.25, 0.15, 0.58], edge: 0.26, anims,
    marks: [{ at: [0.345, 1.80, -0.08], n: [1, 0.3, 0.1], mat: 'eye' }, { at: [-0.345, 1.80, -0.08], n: [-1, 0.3, 0.1], mat: 'eye' }],
    anchors: { fin_foot: { at: [0, 0.40, 0.46] }, fin_tip: { at: [0, -0.1, 0.88] }, blowhole: { at: [0, 1.62, 0.43] }, nose: { at: [0, 2.3, 0.06] }, eye: { at: [0, 1.80, 0.0], bone: 'head' }, flukes: { at: [0, -2.68, 0], bone: 'fluke' } } });
  root.PilotWhaleIso.PATH = { V, roll: ROLL, dive: DIVE, depth: DEPTH };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.PilotWhaleIso;
})(typeof globalThis !== 'undefined' ? globalThis : this);
