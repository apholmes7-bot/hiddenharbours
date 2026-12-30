/* Hidden Harbours: HUMPBACK WHALE rig (Megaptera novaeangliae). Global HumpbackWhaleIso.
   Load mammalCore.js and cetaceanKit.js first. 13 m nose to fluke notch. Flippers near a third of the body,
   edged white; a small fin on a hump two thirds back; a wide tail, white below, that comes up when it dives. */
(function (root) {
  'use strict';
  const C = root.MammalCore, K = root.CetaceanKit;
  const BODY = { length_m: 13, girth_r_m: 1.45, fin_h_m: 0.32, flipper_m: 3.9, fluke_w_m: 4.4 };
  const bones = K.skeleton({ yHead: 3.0, yLoin: -1.2, yStock: -4.0, yFluke: -6.45, nose: 5.8, notch: -7.2, chestY: 0.4, fade: 0.8, flipper: [1.15, 2.2, -0.55], tip: [2.6, 1.0, -0.95] });
  const S = K.spine;
  const shells = () => {
    // long wing, knuckled on its front edge
    const fp = [[1.05, 2.70, -0.50, 1.70, 0.17], [1.75, 2.35, -0.70, 1.35, 0.15], [2.50, 1.85, -0.92, 0.85, 0.12], [3.20, 1.15, -1.08, 0.25, 0.09], [3.75, 0.40, -1.18, -0.30, 0.05], [4.02, -0.35, -1.22, -0.55, 0.02]];
    const flip = fp.map((q) => ({ a: [q[0], q[1], q[2]], b: [q[0] - 0.12, q[3], q[2] - 0.04], t: q[4] }));
    const w = (p, b) => { const t = C.smooth(2.1, 3.1, Math.abs(p[0])), k = p[0] < 0 ? 'L' : 'R'; return [[b['flipper' + k], 1 - t], [b['tip' + k], t]]; };
    const fl = [{ a: [0, -5.95, 0], b: [0, -7.16, 0], t: 0.15 }, { a: [0.45, -6.10, 0], b: [0.42, -7.50, 0], t: 0.13 }, { a: [1.05, -6.42, 0], b: [1.00, -7.66, 0], t: 0.09 }, { a: [1.65, -6.86, 0], b: [1.62, -7.66, 0], t: 0.05 }, { a: [2.05, -7.28, 0], b: [2.02, -7.74, 0], t: 0.025 }, { a: [2.24, -7.70, 0], b: [2.22, -7.84, 0], t: 0.010 }];
    return [
      C.loft('body', [[-7.0, 0, 0.05, 0.10, 0.10], [-6.6, 0, 0.13, 0.25, 0.25], [-5.6, 0, 0.26, 0.48, 0.46], [-4.2, 0, 0.55, 0.72, 0.68], [-2.6, 0, 0.98, 1.02, 0.98], [-0.8, 0, 1.33, 1.28, 1.30], [1.0, 0, 1.45, 1.36, 1.48], [2.6, 0.0, 1.38, 1.24, 1.42], [3.8, -0.05, 1.18, 0.98, 1.22], [4.7, -0.12, 0.90, 0.66, 0.96], [5.4, -0.18, 0.55, 0.38, 0.60], [5.72, -0.20, 0.28, 0.20, 0.30], [5.8, -0.20, 0.01, 0.01, 0.01]], 60, 32),
      C.loft('hump', [[-3.7, 0.60, 0.02, 0.02, 0.02], [-3.2, 0.72, 0.14, 0.20, 0.3], [-2.5, 0.86, 0.20, 0.30, 0.4], [-1.8, 0.98, 0.20, 0.27, 0.4], [-1.0, 1.02, 0.02, 0.02, 0.02]], 16, 12),
      C.fin('dorsal', [{ a: [0, -1.95, 1.18], b: [0, -2.95, 0.92], t: 0.10 }, { a: [0, -2.42, 1.42], b: [0, -2.98, 1.22], t: 0.07 }, { a: [0, -2.86, 1.56], b: [0, -3.04, 1.50], t: 0.025 }], [1, 0, 0], 6),
      C.fin('flipper', flip, [0.1, 0, 1], 12, { weights: w }), C.fin('flipper', C.mirrorX(flip), [-0.1, 0, 1], 12, { weights: w }),
      C.fin('flukes', fl, [0, 0, 1], 12, { bone: 'fluke' }), C.fin('flukes', C.mirrorX(fl), [0, 0, 1], 12, { bone: 'fluke' }),
      // the knobs on the snout
      ...[[0, 5.05, 0.40], [0, 4.45, 0.62], [0.42, 4.75, 0.34], [-0.42, 4.75, 0.34], [0.50, 4.15, 0.62], [-0.50, 4.15, 0.62]].map((q) => { const k = C.loft('knob', [[-0.11, 0, 0.01, 0.01, 0.01], [-0.05, 0, 0.09, 0.09, 0.09], [0.05, 0, 0.09, 0.09, 0.09], [0.11, 0, 0.01, 0.01, 0.01]], 6, 8); k.P = k.P.map((p) => [p[0] + q[0], p[1] + q[1], p[2] + q[2]]); return k; })
    ];
  };
  function paint(part, r) {
    const [x, y, z] = r, X = Math.abs(x);
    if (part === 'flipper') { const lead = y - (2.70 - 0.62 * (X - 1.05) - 0.10 * (X - 1.05) * (X - 1.05)); if (z < -0.52 - 0.21 * (X - 1.05) - 0.02 * (X > 2.4 ? 1 : 0)) return 'white'; return lead > -0.22 || X > 3.35 ? 'white' : 'fin'; }
    if (part === 'flukes') { if (z > -0.003) return 'fin'; const front = -6.02 - 0.56 * X - 0.02 * X * X; return X > 0.24 && X < 1.88 && y < front - 0.16 && y > -7.36 - 0.10 * X ? 'white' : 'fin'; }
    if (part === 'body') { if (z < -0.62 && y > -1.5) return 'belly'; return 'back'; }
    return part === 'dorsal' ? 'fin' : 'back';
  }
  const coats = { wet: {
    back: { ramp: ['#10171d', '#19222a', '#242f39', '#32404b', '#5f7581', '#a3b6be'], sheen: [0.50, 0.90] },
    fin: { ramp: ['#141b22', '#212b34', '#2f3c47', '#465863'], steps: [-0.30, 0.10, 0.66] },
    white: { ramp: ['#7f939b', '#a9b9bd', '#cbd6d7', '#e4ebe9'], steps: [-0.35, 0.05, 0.55] },
    belly: { ramp: ['#1b242b', '#34414a', '#5d6c73', '#87959a'] }, eye: { ramp: ['#080c10'] } } };

  /* ---- movements. s runs with the swimming speed, so nothing slides ---- */
  const V = 1.6, DEPTH = 2.9, roll = K.arch(DEPTH, 0.42, 9.0), last = K.over(DEPTH, 0.12, 9.0, 0.085, 1.9);
  const fp = (a, b, c) => ({ flipperL: { pitch: a, yaw: -b, roll: -c }, flipperR: { pitch: a, yaw: b, roll: c }, tipL: { roll: -c * 0.6 }, tipR: { roll: c * 0.6 } });
  const RISE = [-6.2, 4, 375], ROLL = [-3.8, 12, 334], ARCH = [-2.6, 8, 313];
  const sAt = (q, i) => q[0] + V * q[2] / 1000 * (i + 0.5);
  const down = K.deg({ chest: -76, head: -4, loin: -4, stock: -4, fluke: 6, at: [0, 0, 0] });
  const tailZ = (i) => [-4.9, -4.55, -4.15, -4.05, -4.05, -4.2, -4.7, -5.5, -6.5, -7.6][i];
  const ARCH_END = C.along(bones, S, last, sAt(ARCH, ARCH[1] - 1), fp(0.1, 0.5, 0.2));
  // the flukes are held tipped back: from behind and from either quarter both blades then show their white side
  const tailUp = (i) => { const t = [0.42, 0.68, 0.88, 1, 1, 1, 1, 1, 1, 1][i], p = K.mix(ARCH_END, down, t); p.at = [0, C.lerp(0.4, 0.0, t) - 5.2 * t + 0.4, C.lerp(ARCH_END.at[2], tailZ(i), t)];
    p.fluke = { pitch: [-0.35, -0.38, -0.42, -0.42, -0.38, -0.36, -0.33, -0.28, -0.20, -0.12][i] }; p.stock = { pitch: C.lerp(p.stock.pitch, -0.02, t) }; return Object.assign(p, fp(0.2, 0.7, 0.2)); };
  const anims = {
    travel: { ms: 420, loop: true, frames: K.N(8, (i, n) => Object.assign({ at: [0, 0, -DEPTH] }, K.beat(i, n, 0.20), fp(0, 0.35 + 0.10 * Math.sin(i / n * 2 * Math.PI), 0.10 * Math.cos(i / n * 2 * Math.PI)))) },
    rise: { ms: RISE[2], frames: K.N(RISE[1], (i) => C.along(bones, S, roll, sAt(RISE, i), fp(0.05, 0.4, 0.1))) },
    roll: { ms: ROLL[2], frames: K.N(ROLL[1], (i) => C.along(bones, S, roll, sAt(ROLL, i), fp(0.05, 0.4 + 0.02 * i, 0.1))) },
    arch: { ms: ARCH[2], frames: K.N(ARCH[1], (i) => C.along(bones, S, last, sAt(ARCH, i), fp(0.1, 0.5, 0.2))) },
    tail_up: { ms: 400, frames: K.N(10, tailUp) },
    // on down out of the tail's pose: upright and out of sight, tail beating
    dive: { ms: 350, frames: K.N(6, (i) => Object.assign(K.deg({ at: [0, [-3.5, -3.3, -3.0, -2.6, -2.2, -1.8][i], -7.9 - 0.06 * i], chest: [-74, -72, -69, -66, -63, -60][i], head: -3, loin: [-2, 0, 2, 4, 5, 5][i], stock: [-2, 0, 3, 5, 6, 6][i], fluke: [2, 8, 10, 4, -4, -2][i] }), fp(0.2, 0.6, 0.15))) },
    veer_left: { ms: 450, frames: K.N(4, (i) => Object.assign({ at: [0, 0, -DEPTH - 0.25 * i] }, K.turn(i, 1), fp(0, 0.2, -0.2))) },
    veer_right: { ms: 450, frames: K.N(4, (i) => Object.assign({ at: [0, 0, -DEPTH - 0.25 * i] }, K.turn(i, -1), fp(0, 0.2, -0.2))) },
  };
  root.HumpbackWhaleIso = C.makeRig({ id: 'wildlife.humpback_whale', label: 'HUMPBACK WHALE', body: BODY, bones, spine: S, shells, paint, coats, coat: 'wet', fallback: 'back', steps: [-0.25, 0.15, 0.58], edge: 0.5, anims,
    marks: [{ at: [1.06, 3.95, -0.35], n: [1, 0.2, 0.1], mat: 'eye', size: [2, 1] }, { at: [-1.06, 3.95, -0.35], n: [-1, 0.2, 0.1], mat: 'eye', size: [2, 1] }],
    anchors: { fin_foot: { at: [0, -2.4, 1.12] }, blowhole: { at: [0, 3.55, 0.98] }, nose: { at: [0, 5.8, -0.2] }, tail_root: { at: [0, -6.1, 0], bone: 'fluke' }, tail_notch: { at: [0, -7.16, 0], bone: 'fluke' }, flukes: { at: [0, -7.0, 0], bone: 'fluke' } } });
  root.HumpbackWhaleIso.PATH = { V, rise: RISE, roll: ROLL, arch: ARCH, depth: DEPTH };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.HumpbackWhaleIso;
})(typeof globalThis !== 'undefined' ? globalThis : this);
