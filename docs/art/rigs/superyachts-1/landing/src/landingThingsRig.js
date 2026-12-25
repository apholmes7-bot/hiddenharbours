/* Hidden Harbours: what stands at a helicopter landing place. Plain script, no packages: installs LandingThings.

     LandingThings.IDS                                the pieces
     LandingThings.piece(id)                          -> { id, what, height, foot: [x0, x1, y0, y1], turns, states, lamp }
     LandingThings.faces(id, { t, side, way, strength, frame })  -> flat faces { v, mat, b, db }, metres, +y the way it looks, +z up, foot on the ground at the origin
     LandingThings.matsFor({ night })                 -> { MATS } for the kit's painter: the same ramps by day and at night but for the lamps' own glass

   Turned by the kit's painter. Mind the way it counts: its `dir` 1 turns a thing to the north-WEST on the screen, so a heading k (N, NE, E ..)
   is its dir (8 - k) % 8. The sheets made by build.mjs are in the compass's own order. The wind sock is turned the same way: its heading is
   where the wind blows TO, as the game's wind has it, and the pole stays where it is. Blown straight up or straight down the screen the cloth would
   lie on its own pole and be read for a limp one, so for N and S (way 0 and 4) it is drawn 24 degrees toward the east of the true line.
   Runs that go north to south (ids ending in NS) are drawn at the map's length, not the picture's: their places along y are stretched. */
(function (root) {
  'use strict';
//@@SOLIDS
  const N_S = 1 / Math.sin(DEFAULT_ELEV * DEG);          // the map shows a metre north as 32 px, a standing picture as 20.6: a run going north is drawn this much longer
  // ---- paints: seven tones, dark to light ------------------------------------------------------------------------------------
  const RAMPS = {
    wood: '#34332b #4d4b40 #646054 #7b7567 #928a7b #a7a092 #bcb6a9', oak: '#372820 #4e3c31 #634f40 #78624f #8c7761 #a48f7b #bba995', white: '#5d6260 #7b7e78 #989a91 #b2b2a6 #cccbbe #dbdacf #e8e7dd',
    rust: '#451215 #61211f #7a2f26 #933e2c #ab5237 #c47054 #dc8e72', bone: '#505042 #747260 #96917c #b7af97 #d2c7ae #dbd2bb #e5dcc8', red: '#400813 #5b141c #722022 #8a2c27 #a23f31 #bd614f #d8826e',
    hose: '#423f29 #605b3f #7d7353 #9b8b67 #b4a17c #c4b290 #d5c4a5', slate: '#151e22 #222e33 #2e3c42 #3a4b51 #4b5d64 #697b80 #899a9e', grey: '#373c3e #505759 #677072 #7e888a #949fa1 #a7b1b3 #bbc4c5',
    shingle: '#29231f #3d3530 #4e453f #5f564d #72695f #8d847b #a8a097', brass: '#3c3812 #5a5120 #77672e #947b3d #ae9050 #c0a46a #d3b985', iron: '#0e1114 #171b21 #232a32 #333c46 #4a555f', steel: '#3a4148 #565f66 #7a858c #9fabb1 #c3ced2 #dde5e7',
    lens: '#8a867a #a5a093 #bcb7a9 #d0ccbf #e2dfd4',
  };
  const NIGHT = { lens: '#e8b45c #f2c873 #f9da94 #fde9b8 #fff4d6' };
  function matsFor(o) { const MATS = {}; for (const k in RAMPS) MATS[k] = { ramp: ((o && o.night && NIGHT[k]) || RAMPS[k]).split(' '), off: 0 }; return { MATS }; }

  // ---- the wind sock ------------------------------------------------------------------------------------------------------------
  // how the cloth hangs: where its first length points (degrees under level), how much more it drops by the tail, how far it swings and ripples, how full it is,
  // and how much of its length shows: with no wind it hangs folded against the pole, clearly shorter than when it flies
  const WINDS = { limp: { a: 84, more: 5, yaw: 4, wave: 1.5, full: 0.62, long: 0.62 }, light: { a: 34, more: 22, yaw: 11, wave: 6, full: 0.84 }, fresh: { a: 17, more: 14, yaw: 8, wave: 9, full: 1 }, strong: { a: 3, more: 4, yaw: 5, wave: 7, full: 1 } };
  const STRENGTHS = Object.keys(WINDS), SOCK_FRAMES = 4, SOCK = { pole: 4.30, hoop: 4.02, length: 1.70, mouth: 0.25, tail: 0.13, bands: 5, aside: 24 };
  function cloth(strength, frame) {
    const w = WINDS[strength] || WINDS.fresh, ph = frame / SOCK_FRAMES * 2 * Math.PI, n = 10, S = 8, f = [], R = []; let p = [0, 0.16, SOCK.hoop];
    for (let i = 0; i <= n; i++) { const s = i / n, k = Math.sin(ph - s * 4.4), down = (w.a + w.more * s + k * w.wave * (0.25 + s)) * DEG, yaw = Math.sin(ph + 1.2 - s * 3.2) * w.yaw * (0.25 + s) * DEG, d = [Math.sin(yaw) * Math.cos(down), Math.cos(yaw) * Math.cos(down), -Math.sin(down)];
      const r = lerp(SOCK.mouth, SOCK.tail, s), fat = i === 0 ? 1 : lerp(1, w.full, Math.min(1, s * 3)), e = vn([d[1], -d[0], 0]), u = vx(e, d); R.push(Array.from({ length: S }, (_, q) => { const a = 2 * Math.PI * (q + 0.5) / S; return va(p, va(vm(e, Math.cos(a) * r * fat), vm(u, Math.sin(a) * r * (i === 0 ? 1 : lerp(1, 0.55 + 0.45 * w.full, Math.min(1, s * 3)))))); })); if (i < n) p = va(p, vm(d, SOCK.length * (w.long || 1) / n)); }
    for (let i = 0; i < n; i++) { const c = R[i].reduce((o, q) => va(o, vm(q, 1 / S)), [0, 0, 0]), m = Math.floor(i / n * SOCK.bands) % 2 ? 'bone' : 'rust'; for (let q = 0; q < S; q++) { const j = (q + 1) % S, v = [R[i][q], R[i][j], R[i + 1][j], R[i + 1][q]], mid = vm(va(va(v[0], v[1]), va(v[2], v[3])), 0.25); fc(f, v, m, 0, 0, vs(mid, c)); if (i < 2) fc(f, v, m, -1.6, -0.01, vs(c, mid)); } }
    for (let q = 0; q < S; q++) f.push(...tube(R[0][q], R[0][(q + 1) % S], 0.014, 'iron', 0.8)); return f; }
  function sock(o) { const f = [], st = o.strength || 'fresh'; f.push(...cbox(-0.17, 0.17, -0.17, 0.17, 0, 0.10, 0.05, 'wood', { bt: 0.2 })); f.push(...cyl([0, 0, 0.10], [0, 0, 1.30], 0.062, 0.056, 6, 'white', 0)); f.push(...cyl([0, 0, 1.30], [0, 0, SOCK.pole], 0.056, 0.042, 6, 'white', 0)); f.push(...cyl([0, 0, 0.10], [0, 0, 0.42], 0.068, 0.066, 6, 'rust', 0));
    const a = o.way === 0 ? SOCK.aside * DEG : o.way === 4 ? -SOCK.aside * DEG : 0, c = Math.cos(a), s = Math.sin(a), turn = (l) => a ? l.map((q) => Object.assign({}, q, { v: q.v.map((p) => [p[0] * c + p[1] * s, p[1] * c - p[0] * s, p[2]]) })) : l;
    f.push(...turn(tube([0, 0, SOCK.hoop], [0, 0.16, SOCK.hoop], 0.02, 'iron', 0.6))); f.push(...cyl([0, 0, SOCK.hoop - 0.09], [0, 0, SOCK.hoop + 0.09], 0.07, 0.07, 6, 'iron', 0.8)); f.push(...turn(cloth(st, o.frame | 0))); f.push(...lampHead(SOCK.pole)); return f; }
  // the lamp over it: a small shade on the mast's head, its glass just under the brim
  const lampHead = (z) => [...cyl([0, 0, z], [0, 0, z + 0.10], 0.03, 0.03, 5, 'iron', 0.5), ...cyl([0, 0, z + 0.08], [0, 0, z + 0.17], 0.125, 0.125, 8, 'lens', 0.4), ...cyl([0, 0, z + 0.17], [0, 0, z + 0.27], 0.17, 0.05, 8, 'iron', 1.0)];

  // ---- the low light --------------------------------------------------------------------------------------------------------------
  function edgeLight() { const f = []; f.push(...cyl([0, 0, 0], [0, 0, 0.05], 0.15, 0.14, 8, 'iron', 0.9)); f.push(...cyl([0, 0, 0.05], [0, 0, 0.10], 0.075, 0.075, 6, 'iron', 0.6)); f.push(...cyl([0, 0, 0.10], [0, 0, 0.225], 0.10, 0.10, 8, 'lens', 0.3)); f.push(...cyl([0, 0, 0.225], [0, 0, 0.285], 0.125, 0.06, 8, 'iron', 1.4)); return f; }

  // ---- fences and gates. along(t) lays a run east, or north at the map's length -----------------------------------------------------------
  const lay = (ns) => ns ? (x, y, z) => [-y, x * N_S, z] : (x, y, z) => [x, y, z];
  const put = (fs_, ns, x) => { const s = ns ? N_S : 1; return fs_.map((g) => Object.assign({}, g, { v: g.v.map((p) => ns ? [-p[1], (x || 0) * s + p[0], p[2]] : [(x || 0) + p[0], p[1], p[2]]) })); };   // a thing of its own size, set down at x along the run
  const HIGH = { picket: 0.92, rail: 0.95, quay: 0.98 }, DRESS = Object.keys(HIGH);
  function post(d, ns, x, tall) { const h = (tall ? 0.16 : 0) + HIGH[d], f = [];
    if (d === 'picket') { f.push(...box(-0.055, 0.055, -0.055, 0.055, 0, h + 0.05, 'white', { bs: 0 })); f.push(...box(-0.08, 0.08, -0.08, 0.08, h + 0.05, h + 0.09, 'white', { bt: 0.6 })); }
    else if (d === 'rail') f.push(...cyl([0, 0, 0], [0, 0, h + 0.05], 0.078, 0.066, 7, 'wood', 0, { bc: 0.8 }));
    else { f.push(...cbox(-0.10, 0.10, -0.10, 0.10, 0, 0.03, 0.03, 'iron', { bt: 1 })); f.push(...cyl([0, 0, 0.03], [0, 0, h], 0.042, 0.042, 6, 'grey', 0)); f.push(...ball([0, 0, h - 0.03], 0.065, 0.13, 'grey', 0.4, { n: 6, rows: 3 })); }
    if (tall && d !== 'picket') f.push(...cyl([0, 0, h - 0.17], [0, 0, h + 0.07], d === 'rail' ? 0.084 : 0.060, d === 'rail' ? 0.080 : 0.060, 7, 'white', 0.4));   // a gate's posts wear a coat of lime at the head, so that the way in is found
    return put(f, ns, x); }
  function rails(d, ns, x0, x1) { const L = lay(ns), f = [];
    if (d === 'picket') { for (const z of [0.26, 0.66]) f.push(...beam(L(x0, 0.03, z), L(x1, 0.03, z), 0.035, 0.075, 'white', -0.4)); const n = Math.max(1, Math.round((x1 - x0) / 0.165)); for (let k = 0; k < n; k++) { const x = lerp(x0, x1, (k + 0.5) / n), w = 0.042 * (ns ? N_S * 0.8 : 1), h = HIGH.picket - 0.10 + (k % 5 === 3 ? -0.03 : 0), q = ns ? N_S : 1; const P = [[-w, 0.09], [w, 0.09], [w, h], [0, h + 0.075], [-w, h]]; for (const s of [-1, 1]) fc(f, P.map(([u, z]) => { const p = L(x, 0, z); return ns ? [p[0] - s * 0.018 - 0.02, p[1] + u, z] : [p[0] + u, p[1] - 0.012 + s * 0.018, z]; }), 'white', s > 0 && !ns ? -0.5 : 0.1, 0, ns ? [-s, 0, 0] : [0, s, 0]); if (ns) fc(f, [[0.038, h], [0.002, h], [0.002, h + 0.02], [0.038, h + 0.02]].map(([a, z], i) => [-0.02 - 0.018 + (i === 1 || i === 2 ? 0.036 : 0), x * q + (i > 1 ? w : -w), h + 0.05]), 'white', 0.5, 0, [0, 0, 1]); } }
    else if (d === 'rail') { for (const [z, s] of [[0.42, 1], [0.80, -1]]) { const o = (ns ? -0.075 : 0.02) * s; f.push(...beam(L(x0 - 0.04, o, z), L(x1 + 0.04, o, z + 0.025 * s), 0.06, 0.105, 'wood', ns ? (s > 0 ? -1.6 : -0.6) : 0.2)); } }
    else { for (const [z, o] of [[0.46, -0.06], [0.90, 0.06]]) f.push(...tube(L(x0, ns ? o : 0, z), L(x1, ns ? o : 0, z), 0.028, 'grey', ns && z < 0.6 ? -1.4 : 0.2)); }
    return f; }
  const run = (d, ns, len) => [...post(d, ns, 0), ...rails(d, ns, 0, len)];
  // a gate 1.3 m wide between two taller posts; t 0 shut .. 1 swung right back; side 1 to the south or the west, -1 to the north or the east
  const GAP = 1.30;
  function gate(d, ns, t, side) { const f = [...post(d, ns, 0, true), ...post(d, ns, GAP, true)], a = 1.45 * clamp01(t || 0) * (side < 0 ? -1 : 1), H = HIGH[d], w = GAP - 0.16, z0 = 0.12;
    const L = (u, z, off) => { const e = 0.08 + u, c = Math.cos(a), s = Math.sin(a), k = off || 0; return ns ? [-(e * s) - k * c, (e * c - k * s) * N_S, z] : [e * c + k * s, -e * s + k * c, z]; }, bar = (p, q, b, h, m, tone) => f.push(...beam(p, q, b, h, m, tone || 0)), m = d === 'quay' ? 'grey' : d === 'rail' ? 'wood' : 'white';
    if (d === 'quay') { for (const z of [0.18, 0.54, 0.90]) f.push(...tube(L(0, z), L(w, z), 0.026, m, 0.2)); for (const u of [0, w / 2, w]) f.push(...tube(L(u, 0.18), L(u, 0.90), 0.026, m, 0)); }
    else { for (const z of [z0 + 0.12, H - 0.18]) bar(L(0, z), L(w, z), 0.045, 0.095, m, 0.1); bar(L(0.03, z0 + 0.14, 0.03), L(w - 0.03, H - 0.20, 0.03), 0.03, 0.07, m, -0.4); const n = d === 'picket' ? 7 : 5; for (let k = 0; k < n; k++) { const u = lerp(0.05, w - 0.05, k / (n - 1)), h = H - 0.05 + (d === 'picket' ? 0.05 * Math.cos((k / (n - 1) - 0.5) * 3) : 0); bar(L(u, z0, -0.03), L(u, h, -0.03), 0.075, 0.03, m, 0.2); } }
    for (const z of [0.30, H - 0.24]) bar(L(-0.07, z, -0.02), L(0.10, z, -0.02), 0.03, 0.05, 'iron', 1); bar(L(w - 0.08, H - 0.30, -0.05), L(w + 0.05, H - 0.30, -0.05), 0.04, 0.06, 'iron', 1.2); return f; }

  // ---- a bench, broad boards on two iron ends ------------------------------------------------------------------------------------------------
  function bench() { const f = [], W = 0.82; for (const s of [-1, 1]) { const x = s * (W - 0.12); f.push(...beam([x, 0.22, 0], [x, 0.18, 0.42], 0.05, 0.06, 'iron', 0.7), ...beam([x, -0.24, 0], [x, -0.17, 0.42], 0.05, 0.06, 'iron', 0.7), ...beam([x, -0.17, 0.42], [x, -0.29, 0.86], 0.05, 0.05, 'iron', 0.7), ...beam([x, -0.20, 0.41], [x, 0.23, 0.41], 0.05, 0.05, 'iron', 0.7), ...beam([x, -0.22, 0.64], [x, 0.20, 0.62], 0.05, 0.045, 'iron', 1.2), ...beam([x, 0.20, 0.62], [x, 0.20, 0.42], 0.045, 0.045, 'iron', 0.7)); }
    f.push(...box(-W, W, -0.20, 0.24, 0.42, 0.47, 'oak', { bt: 0.5, bs: 0 })); fc(f, [[-W, 0.045, 0.471], [W, 0.045, 0.471], [W, 0.115, 0.471], [-W, 0.115, 0.471]], 'oak', -1.4, 0.01, [0, 0, 1]);
    const B = (z, o) => (x) => [x, -0.205 - (z - 0.42) * 0.27 + o, z], lay_ = (p, q, t, d, w) => fc(f, [p(-W), p(W), q(W), q(-W)], 'oak', t, d, w); for (const [o, s] of [[0.02, 1], [-0.02, -1]]) { lay_(B(0.52, o), B(0.84, o), 0.3, 0, [0, s, 0.3]); lay_(B(0.645, o), B(0.725, o), -1.4, 0.01, [0, s, 0.3]); } lay_(B(0.84, -0.02), B(0.84, 0.02), 0.9, 0, [0, 0, 1]); lay_(B(0.52, -0.02), B(0.52, 0.02), -1, 0, [0, 0, -1]); for (const s of [-1, 1]) fc(f, [B(0.52, -0.02)(s * W), B(0.52, 0.02)(s * W), B(0.84, 0.02)(s * W), B(0.84, -0.02)(s * W)], 'oak', 0, 0, [s, 0, 0]); return f; }

  // ---- the board: the ring and the H and nothing else ----------------------------------------------------------------------------------------------
  function board() { const f = [], y = 0.05, zc = 1.16; for (const s of [-1, 1]) f.push(...box(s * 0.47 - 0.045, s * 0.47 + 0.045, -0.045, 0.045, 0, 1.60, 'wood')); f.push(...box(-0.43, 0.43, -0.02, y, 0.76, 1.56, 'slate', { bs: 0.4 })); for (const [q, s] of [[y + 0.004, 1], [-0.024, -1]]) fc(f, [[-0.43, q, 0.76], [0.43, q, 0.76], [0.43, q, 0.82], [-0.43, q, 0.82]], 'wood', 0.2, 0.02, [0, s, 0]);
    f.push(...fc([], [[-0.62, -0.17, 1.60], [0.62, -0.17, 1.60], [0.62, 0, 1.74], [-0.62, 0, 1.74]], 'shingle', 0.3, 0, [0, -1, 1]), ...fc([], [[-0.62, 0.20, 1.60], [0.62, 0.20, 1.60], [0.62, 0, 1.74], [-0.62, 0, 1.74]], 'shingle', 0.5, 0, [0, 1, 1]), ...fc([], [[-0.62, 0.20, 1.60], [0.62, 0.20, 1.60], [0.62, 0.20, 1.56], [-0.62, 0.20, 1.56]], 'shingle', -0.5, 0, [0, 1, 0]), ...fc([], [[-0.62, -0.17, 1.60], [0.62, -0.17, 1.60], [0.62, -0.17, 1.56], [-0.62, -0.17, 1.56]], 'shingle', -0.5, 0, [0, -1, 0])); for (const s of [-1, 1]) fc(f, [[s * 0.62, -0.17, 1.57], [s * 0.62, 0.20, 1.57], [s * 0.62, 0, 1.74]], 'wood', 0.2, 0, [s, 0, 0]);
    // drawn a little tall, so that the ring looks round on the screen
    const n = 20, Q = (r, a) => [Math.cos(a) * r, y + 0.006, zc + Math.sin(a) * r * 1.18], R = 0.285, w = 0.060; for (let k = 0; k < n; k++) { const a = k / n * 2 * Math.PI, b = (k + 1) / n * 2 * Math.PI; fc(f, [Q(R, a), Q(R, b), Q(R - w, b), Q(R - w, a)], 'bone', 1.4, 0.02, [0, 1, 0]); }
    for (const [x0, x1, h] of [[-0.128, -0.062, 0.150], [0.062, 0.128, 0.150], [-0.062, 0.062, 0.036]]) fc(f, [[x0, y + 0.006, zc - h], [x1, y + 0.006, zc - h], [x1, y + 0.006, zc + h], [x0, y + 0.006, zc + h]], 'bone', 1.4, 0.02, [0, 1, 0]); return f; }

  // ---- fire: buckets of sand on a stand, or a reel of hose for the quay ---------------------------------------------------------------------
  function buckets() { const f = [], W = 0.78; for (const s of [-1, 1]) { f.push(...box(s * W - 0.05, s * W + 0.05, -0.05, 0.05, 0, 1.16, 'wood')); f.push(...beam([s * W, -0.05, 0.05], [s * W, -0.24, 0.02], 0.07, 0.07, 'wood', 0)); f.push(...box(s * W - 0.06, s * W + 0.06, -0.24, 0.24, 0, 0.07, 'wood', { bt: 0.4 })); } f.push(...box(-W, W, -0.03, 0.03, 0.88, 0.98, 'wood', { bt: 0.4 })); f.push(...box(-W, W, -0.13, 0.17, 0.26, 0.30, 'wood', { bt: 0.5, bs: -0.2 }));
    for (const s of [-1, 1]) f.push(...fc([], [[-W - 0.14, s * 0.27, 1.15], [W + 0.14, s * 0.27, 1.15], [W + 0.14, 0, 1.33], [-W - 0.14, 0, 1.33]], 'shingle', s > 0 ? 0.5 : 0.2, 0, [0, s, 1.4]), ...fc([], [[-W - 0.14, s * 0.27, 1.15], [W + 0.14, s * 0.27, 1.15], [W + 0.14, s * 0.27, 1.11], [-W - 0.14, s * 0.27, 1.11]], 'shingle', -0.6, 0, [0, s, 0]), ...fc([], [[s * (W + 0.14), -0.27, 1.13], [s * (W + 0.14), 0.27, 1.13], [s * (W + 0.14), 0, 1.33]], 'wood', 0, 0, [s, 0, 0]));
    for (let k = -1; k <= 1; k++) { const x = k * 0.48, y = 0.15; f.push(...tube([x, 0.03, 0.93], [x, y, 0.93], 0.016, 'iron', 0.8)); for (const e of [-1, 1]) f.push(...tube([x + e * 0.145, y, 0.72], [x, y, 0.93], 0.012, 'iron', 0.8)); f.push(...cyl([x, y, 0.44], [x, y, 0.72], 0.105, 0.150, 8, 'red', 0.2, { mc: 'hose', bc: 0 })); } return f; }
  function reel() { const f = [], z = 0.52; for (const s of [-1, 1]) { const x = s * 0.33; f.push(...beam([x, 0.30, 0], [x, 0, z + 0.02], 0.05, 0.06, 'grey', 0), ...beam([x, -0.30, 0], [x, 0, z + 0.02], 0.05, 0.06, 'grey', 0), ...box(x - 0.04, x + 0.04, -0.36, 0.36, 0, 0.05, 'grey', { bt: 0.5 })); f.push(...cyl([s * 0.23, 0, z], [s * 0.275, 0, z], 0.41, 0.41, 14, 'red', 0.3, { caps: 2 })); f.push(...cyl([s * 0.275, 0, z], [s * 0.36, 0, z], 0.06, 0.06, 6, 'iron', 1, { caps: 2 })); }
    for (let k = 0; k < 4; k++) { const x0 = -0.23 + k * 0.115; f.push(...cyl([x0, 0, z], [x0 + 0.115, 0, z], 0.325, 0.325, 14, 'hose', k % 2 ? -0.45 : 0.3, { caps: 0 })); } f.push(...tube([0.36, 0, z], [0.44, 0, z], 0.025, 'iron', 1), ...tube([0.44, 0, z], [0.44, 0.14, z + 0.14], 0.025, 'iron', 1), ...tube([0.44, 0.14, z + 0.14], [0.54, 0.14, z + 0.14], 0.03, 'oak', 0.4));
    f.push(...tube([0.06, 0.325, z], [0.06, 0.40, 0.13], 0.045, 'hose', 0), ...cyl([0.06, 0.38, 0.10], [0.30, 0.42, 0.10], 0.042, 0.030, 6, 'brass', 0.6, { caps: 2 })); return f; }

  // ---- a ring to lash her down by, let in flush ---------------------------------------------------------------------------------------------
  function tieRing() { const f = [], P = (x, y, z) => [x, y * N_S, z]; fc(f, [P(-0.17, -0.13, 0.012), P(0.17, -0.13, 0.012), P(0.17, 0.13, 0.012), P(-0.17, 0.13, 0.012)], 'iron', 0.2, 0, [0, 0, 1]); fc(f, [P(-0.14, -0.10, 0.016), P(0.14, -0.10, 0.016), P(0.14, 0.10, 0.016), P(-0.14, 0.10, 0.016)], 'iron', 1.0, 0.01, [0, 0, 1]); const n = 14; for (let k = 0; k < n; k++) { const a = k / n * 2 * Math.PI, b = (k + 1) / n * 2 * Math.PI, q = (r, t) => P(Math.cos(t) * r, Math.sin(t) * r, 0.05); fc(f, [q(0.125, a), q(0.125, b), q(0.075, b), q(0.075, a)], 'grey', a < 3.4 && a > 0.4 ? -0.4 : -1.6, 0.03, [0, 0, 1]); } return f; }

  // ---- the list ---------------------------------------------------------------------------------------------------------------------------------
  const L_ = {}, def = (id, o) => { L_[id] = Object.assign({ id, turns: 1, states: null, lamp: null }, o); }, top = (f) => Math.round(Math.max(...f.map((q) => Math.max(...q.v.map((p) => p[2])))) * 100) / 100;
  def('sock', { what: 'wind sock on a 4.3 m pole, a lamp at the head', height: 4.57, foot: [-0.17, 0.17, -0.17, 0.17], turns: 8, states: STRENGTHS, frames: SOCK_FRAMES, sweep: 2.0, lamp: { at: [0, 0, SOCK.pole + 0.12], colour: '#ffd39a', reach: 3.4, strength: 0.55 }, build: sock });
  def('edgeLight', { what: 'low light with an iron cap', height: 0.29, foot: [-0.15, 0.15, -0.15, 0.15], lamp: { at: [0, 0, 0.17], colour: '#ffd39a', reach: 1.7, strength: 0.5 }, build: edgeLight });
  for (const d of DRESS) { const say = { picket: 'white pickets', rail: 'grey split rails', quay: 'iron posts and two bars' }[d], D = d[0].toUpperCase() + d.slice(1);
    for (const ns of [0, 1]) { const E_ = ns ? 'NS' : 'EW'; def('fence' + D + E_, { what: say + ', a 2 m length running ' + (ns ? 'north' : 'east') + ' from its post', height: top(run(d, ns, 2)), foot: ns ? [-0.08, 0.08, 0, 2] : [0, 2, -0.08, 0.08], ns: !!ns, build: () => run(d, ns, 2) }); def('gate' + D + E_, { what: say + ', a gate 1.3 m wide in a run going ' + (ns ? 'north' : 'east'), height: top(gate(d, ns, 0, 1)), foot: ns ? [-0.08, 0.08, 0, GAP] : [0, GAP, -0.08, 0.08], ns: !!ns, states: ['shut', 'half', 'open', 'halfBack', 'openBack'], build: (o) => gate(d, ns, o.t, o.side) }); }
    def('post' + D, { what: say + ', the post that ends a run', height: top(post(d, 0, 0)), foot: [-0.08, 0.08, -0.08, 0.08], build: () => post(d, 0, 0) }); }
  def('bench', { what: 'bench for two, broad oak boards on iron ends', height: 0.88, foot: [-0.82, 0.82, -0.30, 0.24], turns: 8, build: bench });
  def('board', { what: 'board under a small roof: the ring and the H, no words', height: 1.74, foot: [-0.52, 0.52, -0.05, 0.05], turns: 8, build: board });
  def('buckets', { what: 'three red buckets of sand on a roofed stand', height: 1.33, foot: [-0.84, 0.84, -0.24, 0.26], turns: 8, build: buckets });
  def('reel', { what: 'hose on a red reel, brass nozzle', height: 0.94, foot: [-0.38, 0.54, -0.36, 0.44], turns: 8, build: reel });
  def('tieRing', { what: 'iron ring in a flush plate, to lash her down by', height: 0.06, foot: [-0.17, 0.17, -0.13, 0.13], flat: true, build: tieRing });
  const piece = (id) => { const p = L_[id]; if (!p) throw new Error('no such piece: ' + id); return p; };
  root.LandingThings = { IDS: Object.keys(L_), piece, faces: (id, o) => piece(id).build(o || {}), matsFor, STRENGTHS, SOCK_FRAMES, SOCK, DRESS, GATE_WIDE: GAP, N_S };
})(typeof globalThis !== 'undefined' ? globalThis : this);
