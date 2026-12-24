/* CATCH STORAGE, THE HAND PAIL: 0.30 m across the lip, 0.28 m high, as bucketRig.js has it; the same wire bail and wooden roller.
   What is new: no dark line, and a pale rolled lip all the way round.
     StoragePail.faces({ held })     held: the bail stands up and 0,0,0 is the grip; else the bail lies down and 0,0,0 is the ground
     StoragePail.view(dir)           48 x 52, the ground at (24,42): { rgba, part }; part 'in' is the inside wall and floor
   Loads after storageFaces.js.  Exposes globalThis.StoragePail. */
(function (root) {
  'use strict';
  const F = root.StorageFaces, RB = 0.115, RT = 0.15, H = 0.28, BAIL = 0.13, LIP = 0.030, INNER = 0.122;
  const MATS = { STEEL: ['#454d55', '#626c74', '#7f8a91', '#98a4aa', '#b2bdc2'], LIP: ['#87949b', '#97a4aa', '#a6b2b8', '#b3bfc4', '#c1ccd0'], INSIDE: ['#23292e', '#2b3238', '#3a434a', '#4d575e', '#5d686f'], WIRE: ['#565f66', '#5f6970', '#6b767d', '#78848b', '#8a969c'], WOOD: ['#4a3626', '#5e4630', '#775638', '#8a6a48', '#a07f59'] };
  const W = 48, HH = 52, CX = 24, CY = 42, K = Math.SQRT2 - 1;
  const ring = (r, z) => [[r, -r * K], [r, r * K], [r * K, r], [-r * K, r], [-r, r * K], [-r, -r * K], [-r * K, -r], [r * K, -r]].map(([x, y]) => [x, y, z]);
  const rAt = (z) => RB + (RT - RB) * z / H;
  function bailPoints(held) { const a = held ? 0 : 122 * Math.PI / 180, z0 = H - 0.028, R = RT + 0.004, n = 8, out = []; for (let i = 0; i <= n; i++) { const t = Math.PI * i / n, up = (BAIL + 0.028) * Math.sin(t); out.push([R * Math.cos(t), -up * Math.sin(a), z0 + up * Math.cos(a)]); } return out; }
  function faces(o) {
    const held = !!(o && o.held), out = [], q = (...a) => out.push(F.quad(...a)), dz = held ? -(H + BAIL) : 0;
    const b0 = ring(RB, 0), b1 = ring(rAt(H - LIP), H - LIP), t0 = ring(RT + 0.004, H - LIP), t1 = ring(RT + 0.004, H), i1 = ring(INNER, H), i0 = ring(RB - 0.02, 0.02), im = ring(0.113, 0.17);
    for (let k = 0; k < 8; k++) { const j = (k + 1) % 8;
      q(b0[k], b0[j], b1[j], b1[k], 'STEEL', -0.1, 'body'); q(t0[k], t0[j], t1[j], t1[k], 'LIP', 0, 'lip'); q(t1[k], t1[j], i1[j], i1[k], 'LIP', 0.3, 'lip'); q(i1[k], i1[j], im[j], im[k], 'INSIDE', 0.6, 'in'); q(im[k], im[j], i0[j], i0[k], 'INSIDE', -0.8, 'in'); }
    q(i0[0], i0[1], i0[2], i0[3], 'INSIDE', -1.2, 'in'); q(i0[0], i0[3], i0[4], i0[7], 'INSIDE', -1.2, 'in'); q(i0[7], i0[4], i0[5], i0[6], 'INSIDE', -1.2, 'in');
    q(b0[3], b0[2], b0[1], b0[0], 'STEEL', -1, 'body'); q(b0[4], b0[3], b0[0], b0[7], 'STEEL', -1, 'body'); q(b0[5], b0[4], b0[7], b0[6], 'STEEL', -1, 'body');
    const p = bailPoints(held), r = 0.006, up = held ? [0, 1, 0] : [0, 0, 1];                 // the wire: two thin strips, crossed; the sheet draws it as a line
    for (let i = 0; i + 1 < p.length; i++) { const a = p[i], b = p[i + 1], d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], s = [d[1] * up[2] - d[2] * up[1], d[2] * up[0] - d[0] * up[2], d[0] * up[1] - d[1] * up[0]], m = Math.hypot(...s) || 1, e = s.map((c) => c / m * r), g = up.map((c) => c * r);
      for (const w of [e, g]) q(a.map((c, k) => c - w[k]), b.map((c, k) => c - w[k]), b.map((c, k) => c + w[k]), a.map((c, k) => c + w[k]), 'WIRE', 0, 'wire', { twoSided: true, sheet: false }); }
    const g = p[4], x = 0.045, y = 0.015, P = (sx, sy, sz) => [g[0] + sx * x, g[1] + sy * y, g[2] + sz * y];
    q(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), 'WOOD', 0, 'grip'); q(P(1, 1, -1), P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), 'WOOD', 0, 'grip');
    q(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), 'WOOD', 0, 'grip'); q(P(1, 1, -1), P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), 'WOOD', 0, 'grip');
    q(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), 'WOOD', 0, 'grip'); q(P(-1, 1, -1), P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), 'WOOD', 0, 'grip');
    if (dz) for (const f of out) f.v = f.v.map((c) => [c[0], c[1], c[2] + dz]);
    return out;
  }
  const memo = [];
  function view(dir) {
    if (memo[dir]) return memo[dir];
    const p2 = (p) => p[2] < -0.12, fs = faces(), im = F.paint(fs, MATS, { w: W, h: HH, cx: CX, cy: CY, dir }), B = F.cam(dir), pts = bailPoints(false).map((p) => F.project(p, B, CX, CY));
    // the bail lying down: seen only where it passes in front of the pail or clear of it
    F.line(pts.map((p) => [p[0] - 0.5, p[1] - 0.5]), (x, y, i) => { const k = y * W + x, near = p2(pts[i]) && p2(pts[i + 1]); if (im.part[k] === 'grip') return; if (im.part[k] ? (near && im.part[k] === 'body') : true) { F.put(im.rgba, k, MATS.WIRE[im.part[k] ? 0 : 2]); im.part[k] = 'wire'; } });
    return (memo[dir] = im);
  }
  root.StoragePail = { W, H: HH, cx: CX, cy: CY, faces, view, MATS, dims: { across: 2 * RT, foot: 2 * RB, high: H, bail: BAIL, inner: INNER }, bailPoints };
})(typeof globalThis !== 'undefined' ? globalThis : this);
/* the pail as a container for CatchFill */
(function (root) {
  'use strict'; const P = root.StoragePail;
  const c = P.container = { id: 'pail', W: P.W, H: P.H, cx: P.cx, cy: P.cy, steps: ['few', 'half', 'full', 'brim'], half: [0.115, 0.115], round: true, gap: 0.068, airy: true, view: P.view, floor: 0,
    // the surface, in metres above the ground: a pixel or more a step.  These are pixels first (24.5 to the metre upright), not litres
    surface: (step) => [0.185, 0.225, 0.262, 0.325][step], mound: () => 29,
    // for the faces: the inside is a cone 0.095 m in radius at the floor and 0.12 at the lip
    wall: (p, stand) => { const r = Math.hypot(p[0], p[1]), z = p[2], R = 0.095 + 0.025 * Math.max(0, Math.min(1, z / P.dims.high)); if (r <= R || z >= P.dims.high + 0.004) return p; return !stand && r > 0.125 ? [p[0], p[1], P.dims.high + 0.006 + (z > 0.2 ? (z - 0.2) * 0.3 : 0)] : [p[0] * R / r, p[1] * R / r, z]; },
    /* what a body may fill at each step: row 33 is the mouth's highest row inside, 37 its lowest.  Tails and claws go where they like */
    zone: (step, dir, small) => { const top = (small ? [36, 35, 33] : [34, 34, 33])[step]; return step < 3 ? (x, y) => y >= top : (x, y) => ((x + 0.5 - 24) / 4.6) ** 2 + ((y + 0.5 - 35.2) / 6) ** 2 <= 1; } };
  root.CatchContainers = root.CatchContainers || {}; root.CatchContainers.pail = c;
})(typeof globalThis !== 'undefined' ? globalThis : this);
