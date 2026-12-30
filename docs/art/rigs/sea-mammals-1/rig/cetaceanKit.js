/* Hidden Harbours: what the three whales share. Global CetaceanKit. Load mammalCore.js first.
   A whale here surfaces the way a real one does: its body slides along one fixed arch in the water, so the
   blowhole, the fin and the tail stock come up at the SAME place one after another while the animal swims on
   through it. One number drives it: s, the metres of arch the pivot has passed. */
(function (root) {
  'use strict';
  const C = root.MammalCore, D = Math.PI / 180, I = Infinity;
  /* o: yHead (joint), yLoin, yStock, yFluke, nose, notch, chestY, flipper:{at}, tip:{at} */
  function skeleton(o) {
    const f = o.fade, b = [
      { name: 'chest', parent: null, at: [0, o.chestY, 0], span: [o.yLoin, o.yHead], fade: f },
      { name: 'head', parent: 'chest', at: [0, o.yHead, 0], span: [o.yHead, I], end: o.nose, fade: f },
      { name: 'loin', parent: 'chest', at: [0, o.yLoin, 0], span: [o.yStock, o.yLoin], fade: f },
      { name: 'stock', parent: 'loin', at: [0, o.yStock, 0], span: [o.yFluke, o.yStock], fade: f * 0.9 },
      { name: 'fluke', parent: 'stock', at: [0, o.yFluke, 0], span: [-I, o.yFluke], end: o.notch, fade: f * 0.35 }];
    for (const [k, s] of [['L', -1], ['R', 1]]) { b.push({ name: 'flipper' + k, parent: 'chest', at: [s * o.flipper[0], o.flipper[1], o.flipper[2]] });
      if (o.tip) b.push({ name: 'tip' + k, parent: 'flipper' + k, at: [s * o.tip[0], o.tip[1], o.tip[2]] }); }
    return b;
  }
  const spine = ['chest', 'head', 'loin', 'stock', 'fluke'];
  // arch: level at -depth, up to -crown at s = 0 over half metres, down again. Radians of slope come from it.
  const arch = (depth, crown, half) => (X) => { const u = Math.min(1, Math.abs(X) / half); return -depth + (depth - crown) * (0.5 + 0.5 * Math.cos(Math.PI * u)); };
  // the last one: the same way up, then it keeps going over and down
  const over = (depth, crown, half, k, cap) => (X) => X <= 0 ? arch(depth, crown, half)(X) : -crown - k * X * X / (1 + X * k / cap);
  const mix = (a, b, t) => { const o = { at: [0, 1, 2].map((k) => C.lerp(a.at[k], b.at[k], t)) }; for (const n of new Set(Object.keys(a).concat(Object.keys(b)))) { if (n === 'at') continue; const p = a[n] || {}, q = b[n] || {}; if (typeof p !== 'object' || typeof q !== 'object') continue; o[n] = {}; for (const k of ['pitch', 'yaw', 'roll']) o[n][k] = C.lerp(p[k] || 0, q[k] || 0, t); } return o; };
  const N = (n, f) => Array.from({ length: n }, (_, i) => f(i, n));
  const beat = (i, n, a) => { const p = i / n * 2 * Math.PI; return { chest: { pitch: -0.10 * a * Math.sin(p + 0.6) }, loin: { pitch: a * 0.40 * Math.sin(p) }, stock: { pitch: a * 0.8 * Math.sin(p - 0.8) }, fluke: { pitch: a * Math.sin(p - 1.7) } }; };
  const turn = (i, s, k) => { const a = [0.35, 0.9, 1, 0.5][i] * (k || 1); return { chest: { roll: -s * 0.40 * a, pitch: -0.08 * a }, head: { yaw: s * 0.16 * a }, loin: { yaw: -s * 0.17 * a }, stock: { yaw: -s * 0.19 * a, pitch: 0.08 * a }, fluke: { yaw: -s * 0.10 * a, pitch: 0.12 * a } }; };
  const deg = (o) => { const p = {}; for (const k in o) p[k] = k === 'at' ? o[k] : Array.isArray(o[k]) ? { pitch: o[k][0] * D, yaw: (o[k][1] || 0) * D, roll: (o[k][2] || 0) * D } : { pitch: o[k] * D }; return p; };
  root.CetaceanKit = { skeleton, spine, arch, over, mix, N, beat, turn, deg };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.CetaceanKit;
})(typeof globalThis !== 'undefined' ? globalThis : this);
