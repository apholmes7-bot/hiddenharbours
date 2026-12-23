/* Hidden Harbours: GREY SEAL rig (Halichoerus grypus). Global GreySealIso. Load mammalCore.js first.
   2.3 m nose to hind flippers. Known by a long straight nose that runs level from the crown, a heavy body
   and a few large patches. On land the belly flattens on the rock and it moves by humping: it cannot walk on
   its hind flippers. In the water it hangs upright with the head out.

   Two sheets are cut from this one body: sheet A (today's code, facing west, lit from straight above, water line
   painted) and set B (eight headings, height pictures, dry and wet coats). tools/bake.cjs makes both. */
(function (root) {
  'use strict';
  const C = root.MammalCore, I = Infinity, D = Math.PI / 180;
  const BODY = { length_m: 2.3, girth_r_m: 0.33, head_m: 0.32, draft_m: 1.5, lie_z_m: 0.28 };
  const bones = [
    { name: 'chest', parent: null, at: [0, 0.20, 0], span: [-0.10, 0.56], fade: 0.16 },
    { name: 'neck', parent: 'chest', at: [0, 0.56, 0], span: [0.56, 0.80], fade: 0.09 },
    { name: 'head', parent: 'neck', at: [0, 0.80, 0], span: [0.80, I], end: 1.12, fade: 0.05 },
    { name: 'loin', parent: 'chest', at: [0, -0.10, 0], span: [-0.52, -0.10], fade: 0.16 },
    { name: 'hip', parent: 'loin', at: [0, -0.52, 0], span: [-0.90, -0.52], fade: 0.12 },
    { name: 'tail', parent: 'hip', at: [0, -0.90, 0], span: [-I, -0.90], end: -1.18, fade: 0.04 },
    { name: 'flipperL', parent: 'chest', at: [-0.20, 0.46, -0.10] }, { name: 'flipperR', parent: 'chest', at: [0.20, 0.46, -0.10] },
  ];
  const spine = ['chest', 'neck', 'head', 'loin', 'hip', 'tail'];
  const shells = () => {
    const fore = [{ a: [0.24, 0.50, -0.12], b: [0.24, 0.35, -0.14], t: 0.030 }, { a: [0.35, 0.42, -0.20], b: [0.33, 0.26, -0.21], t: 0.022 }, { a: [0.40, 0.25, -0.25], b: [0.37, 0.17, -0.25], t: 0.010 }];
    const hind = [{ a: [0.045, -0.90, 0.050], b: [0.045, -0.90, -0.055], t: 0.030 }, { a: [0.075, -1.03, 0.070], b: [0.065, -1.03, -0.060], t: 0.024 }, { a: [0.105, -1.18, 0.100], b: [0.085, -1.15, -0.075], t: 0.010 }];
    return [
      C.loft('body', [[-0.98, 0, 0.010, 0.010, 0.010], [-0.92, 0, 0.080, 0.062, 0.062], [-0.75, 0, 0.150, 0.125, 0.125], [-0.45, 0, 0.255, 0.225, 0.235], [-0.10, 0, 0.325, 0.285, 0.300], [0.20, 0, 0.340, 0.300, 0.310], [0.42, 0.005, 0.310, 0.280, 0.290], [0.60, 0.015, 0.250, 0.238, 0.240], [0.72, 0.025, 0.198, 0.196, 0.195], [0.82, 0.030, 0.158, 0.160, 0.155], [0.90, 0.030, 0.138, 0.146, 0.140], [0.97, 0.028, 0.112, 0.130, 0.125], [1.04, 0.024, 0.095, 0.112, 0.110], [1.09, 0.018, 0.080, 0.090, 0.096], [1.115, 0.012, 0.058, 0.060, 0.070], [1.12, 0.010, 0.002, 0.002, 0.002]], 54, 28),
      C.fin('foreflipper', fore, [0.4, 0, 1], 5, { bone: 'flipperR' }), C.fin('foreflipper', C.mirrorX(fore), [-0.4, 0, 1], 5, { bone: 'flipperL' }),
      C.fin('hindflipper', hind, [1, 0, 0], 5, { bone: 'tail' }), C.fin('hindflipper', C.mirrorX(hind), [1, 0, 0], 5, { bone: 'tail' }),
    ];
  };
  // A few LARGE patches, each a soft-cornered blot in the body's own metres: [y, x, z, radius along, radius round]
  const PATCH = [[0.36, -0.13, 0.25, 0.20, 0.15], [-0.10, -0.30, 0.02, 0.15, 0.13], [-0.02, 0.22, 0.17, 0.24, 0.17], [-0.42, -0.10, 0.20, 0.21, 0.16], [0.46, 0.28, -0.02, 0.15, 0.13], [-0.56, 0.17, 0.02, 0.12, 0.12], [0.70, -0.17, 0.02, 0.09, 0.10]];
  function paint(part, r) {
    if (part !== 'body') return 'flipper';
    const [x, y, z] = r; if (y > 1.085 && z > -0.02 && z < 0.09 && Math.abs(x) < 0.062) return 'nose'; if (y > 0.985 && z < 0.045) return 'muzzle';
    if (y < 0.80) for (const q of PATCH) { const dy = (y - q[0]) / q[3], dx = x - q[1], dz = z - q[2], a = Math.atan2(dz, dy * 0.12), d = Math.hypot(dy, Math.hypot(dx, dz) / q[4]); if (d < 1 + 0.22 * Math.sin(2 * a + q[0] * 9) + 0.12 * Math.sin(3 * a + q[1] * 20)) return 'patch'; }
    return z < -0.10 + 0.10 * C.smooth(0.3, 0.9, y) ? 'belly' : 'coat';
  }
  /* coats. DRY fur is matt and pale; WET is darker, closer together, with a stepped shine on the upper left. */
  const dry = (coat, patch, belly, flip, muzzle) => ({ coat: { ramp: coat }, patch: { ramp: patch }, belly: { ramp: belly }, flipper: { ramp: flip }, muzzle: { ramp: muzzle }, nose: { ramp: ['#2a2b2e'] }, eye: { ramp: ['#0d0f12'] }, mouth: { ramp: ['#33292b'] } });
  const wet = (o, s1, s2) => { const r = {}; for (const k in o) { const m = o[k], shine = k === 'coat' || k === 'patch'; r[k] = shine ? { ramp: m.ramp.concat([s1, s2]), sheen: [0.79, 0.94] } : m; } return r; };
  const coats = {
    pale_dry: dry(['#6b6d6d', '#8a8c89', '#a6a7a1', '#bdbdb4'], ['#474b4e', '#5b6062', '#707574', '#858984'], ['#7d7b74', '#9f9d93', '#bfbcaf', '#d3cfc1'], ['#5e6262', '#777a78', '#8f918d', '#a5a69f'], ['#8f8c84', '#b1aea3', '#c8c4b7', '#d6d2c5']),
    pale_wet: wet(dry(['#41484d', '#586167', '#6e777b', '#838c8e'], ['#2a3136', '#384046', '#485157', '#5b656a'], ['#5a5d5c', '#767976', '#91938d', '#a5a69e'], ['#3a4147', '#4d555b', '#636c71', '#7d878a'], ['#6b6d6a', '#878984', '#a0a19a', '#b2b2aa']), '#aab4b6', '#d5dddd'),
    brown_dry: dry(['#5d5044', '#786857', '#94826c', '#a99780'], ['#352c27', '#453a32', '#574a3f', '#66584a'], ['#6e6152', '#8e7e69', '#ab9a81', '#bfae94'], ['#4f443a', '#665849', '#7d6d5a', '#917f69'], ['#7e705d', '#a08f77', '#b8a78d', '#c8b89d']),
    brown_wet: wet(dry(['#382f29', '#4b4037', '#5f5245', '#716252'], ['#1f1a18', '#2a2320', '#362e29', '#423832'], ['#4d443a', '#655a4c', '#7d705e', '#90826d'], ['#312a26', '#433a32', '#564b40', '#6a5d4e'], ['#5d5346', '#776b5a', '#8f816c', '#a0927b']), '#a39b8e', '#d3cec3'),
    dark_dry: dry(['#34373c', '#45494f', '#585c62', '#686c71'], ['#23262a', '#303338', '#3f4348', '#4d5156'], ['#4a4c50', '#5f6266', '#74777a', '#85888a'], ['#2f3337', '#404449', '#53575c', '#64686d'], ['#575a5d', '#6e7174', '#84878a', '#94979a']),
    dark_wet: wet(dry(['#1c2025', '#282d33', '#353b42', '#424950'], ['#121519', '#1a1e23', '#23282e', '#2c3238'], ['#303439', '#41464b', '#53585d', '#62676b'], ['#191d22', '#242a30', '#31383f', '#3f474e'], ['#3b3f43', '#4d5256', '#60656a', '#70757a']), '#8896a0', '#c3ced3'),
  };

  /* ---- poses. Angles in degrees; for the bones behind the chest, minus lifts the tail. ---- */
  const LIE = BODY.lie_z_m;
  function P(o) { const p = { at: [0, 0, o.z != null ? o.z : LIE], water: o.water || 0, mouth: o.mouth || 0 }; if (!o.free) p.ground = 0;
    for (const k of ['chest', 'neck', 'head', 'loin', 'hip', 'tail']) { const v = o[k]; if (v != null) p[k] = Array.isArray(v) ? { pitch: v[0] * D, yaw: (v[1] || 0) * D, roll: (v[2] || 0) * D } : { pitch: v * D }; }
    const f = o.fore || (o.free ? [0, 0] : [2, 9]); p.flipperL = { pitch: f[0] * D, yaw: f[1] * D }; p.flipperR = { pitch: f[0] * D, yaw: -f[1] * D }; if (o.wave) p.flipperL = { pitch: o.wave * D, yaw: 0 }; if (o.up) p.at[1] = o.up; return p; }
  const flat = (o) => P(Object.assign({ chest: -2, neck: -9, head: 6, loin: 2, hip: 3, tail: 2 }, o));
  const banana = (o) => P(Object.assign({ chest: 7, neck: 26, head: -16, loin: -12, hip: -26, tail: -22, z: LIE + 0.01 }, o));
  const side = (o) => P(Object.assign({ chest: [0, 0, 74], neck: [0, 6], head: [2, 4], loin: 0, hip: [0, 5], tail: [0, 6], z: 0.33, fore: [-10, 20] }, o));
  const watch = (o) => P(Object.assign({ chest: 9, neck: 38, head: -36, loin: -7, hip: -3, tail: -4, z: LIE + 0.035 }, o));
  const bottle = (o) => P(Object.assign({ free: true, up: -0.37, chest: 66, neck: 6, head: -66, loin: 6, hip: 8, tail: 6, z: -0.46 }, o));
  // looking round: the head stays where it is and the body turns under it
  const look = (a, o) => { const p = bottle(Object.assign({ chest: [66, a], head: -66 }, o)), r = 0.37; p.at[0] = r * Math.sin(a * D); p.at[1] = -r * Math.cos(a * D); return p; };
  const anims = {
    rest: { ms: 200, loop: true, frames: [flat({}), flat({ z: LIE + 0.035, neck: -11 }), banana({}), banana({ z: LIE + 0.045, neck: 31, hip: -31 }), side({}), side({ z: 0.36, wave: -60 })] },
    alert: { ms: 800, frames: [watch({ chest: 4, neck: 22, head: -18, z: LIE + 0.02 }), watch({ neck: 46, head: -40 }), watch({ neck: [40, 14], head: [-36, 26] }), watch({ head: [-33, 10], mouth: 1 })] },
    // into the water, nose first. Frames 0 and 1 are on the rock. Backwards it is a seal shuffling back out.
    slide: { ms: 200, frames: [P({ chest: 3, neck: 16, head: -14, loin: 2, hip: 3 }), P({ chest: -16, neck: 6, head: 14, loin: 30, hip: 8, tail: -14, z: LIE + 0.12 }),
      P({ free: true, chest: -10, neck: 12, head: 8, loin: 8, hip: 4, z: 0.06 }), P({ free: true, chest: -9, neck: 16, head: 8, loin: 6, hip: 3, z: -0.03 }), P({ free: true, chest: -2, neck: 16, head: -4, loin: 4, hip: 4, z: -0.12 }), P({ free: true, chest: 14, neck: 22, head: -28, loin: 6, hip: 4, z: -0.23 })] },
    slide_dry: { ms: 200, frames: [P({ chest: 3, neck: 16, head: -14, loin: 2, hip: 3 }), P({ chest: -16, neck: 6, head: 14, loin: 30, hip: 8, tail: -14, z: LIE + 0.12 }),
      P({ chest: 3, neck: 12, head: -10, loin: 3, hip: 3 }), P({ chest: -14, neck: 8, head: 10, loin: 26, hip: 8, tail: -12, z: LIE + 0.10 }), P({ chest: 4, neck: 14, head: -14, loin: 2, hip: 3 }), P({ chest: -17, neck: 4, head: 16, loin: 32, hip: 9, tail: -14, z: LIE + 0.13 })] },
    // out of the water, facing the rock: chin up, foreflippers down, one heave after another
    haulout: { ms: 260, frames: [P({ free: true, chest: 40, neck: 10, head: -44, loin: 6, hip: 6, z: -0.42 }), P({ free: true, chest: 34, neck: 12, head: -40, loin: -4, hip: 2, z: -0.18, fore: [-30, 15] }), P({ free: true, chest: 24, neck: 14, head: -34, loin: -4, hip: 4, z: 0.02, fore: [-24, 10] }), P({ chest: 10, neck: 14, head: -20, loin: -4, hip: -3, tail: -4, z: LIE + 0.02 }), P({ chest: -14, neck: 10, head: 6, loin: 28, hip: 6, tail: -12, z: LIE + 0.11 }), P({ chest: 3, neck: 18, head: -16, loin: 2, hip: 3 })] },
    swim: { ms: 400, loop: true, frames: [bottle({}), bottle({ z: -0.505, chest: 64, head: -60 }), look(62), look(-62)] },
    dive: { ms: 200, frames: [bottle({ z: -0.53, head: -46 }), bottle({ z: -0.72, head: -28 }), P({ free: true, chest: 20, neck: -10, head: -20, loin: 10, hip: 10, z: -0.75 }), P({ free: true, chest: -20, neck: -14, head: -10, loin: 12, hip: 12, z: -1.05 }), P({ free: true, chest: -34, neck: -10, head: -4, loin: 10, hip: 10, z: -1.45 })] },
  };
  const eye = (s) => ({ at: [s * 0.122, 0.945, 0.085], n: [s, 0.45, 0.35], bone: 'head', mat: 'eye', size: [1, 2], min: 0.12 });
  root.GreySealIso = C.makeRig({ id: 'wildlife.grey_seal', label: 'GREY SEAL', body: BODY, bones, spine, shells, paint, coats, coat: 'pale_dry', fallback: 'coat', steps: [-0.12, 0.34, 0.74], edge: 0.10,
    anims, marks: [eye(1), eye(-1), { at: [0.092, 1.035, -0.045], n: [1, 0.3, -0.1], bone: 'head', mat: 'mouth', size: [2, 1], when: (p) => p.mouth > 0 }, { at: [-0.092, 1.035, -0.045], n: [-1, 0.3, -0.1], bone: 'head', mat: 'mouth', size: [2, 1], when: (p) => p.mouth > 0 }],
    anchors: { body_middle: { at: [0, 0.0, 0.10] }, head: { at: [0, 0.95, 0.03], bone: 'head' }, eye: { at: [0, 0.955, 0.07], bone: 'head' }, nose: { at: [0, 1.12, 0.02], bone: 'head' } } });
  if (typeof module !== 'undefined' && module.exports) module.exports = root.GreySealIso;
})(typeof globalThis !== 'undefined' ? globalThis : this);
