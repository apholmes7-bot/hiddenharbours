/* PLATES FOR THE FIELD GUIDE, 160 x 96, in flat steps: the lobster and the hen carrying eggs, the sea scallop, the surf clam, and
   the flounder lying the right way up: head to the right, the back's edge on top, both eyes on her upper side.
     Plates2.render(name, large) -> rgba.  P holds the old scales, pixels to the metre.   Exposes globalThis.Plates2. */
(function (root) {
  'use strict';
  const W = 160, H = 96, K = root.SeaLifeColours, D = root.PixelDraw, S = root.SolidParts, X = root.Finfish1;
  const P = { lobster: [180, 320], sea_scallop: [800, 900], atlantic_surf_clam: [500, 720], flounder: [200, 380] };
  const paint = (c) => { const o = new Uint8ClampedArray(W * H * 4); c.forEach((h, i) => { if (h) o.set([...K.rgb(h), 255], i * 4); }); return o; };
  const inside = (p, x, y) => { let r = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) { const a = p[i], b = p[j]; if ((a[1] > y) !== (b[1] > y) && x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]) r = !r; } return r; };
  function smooth(p, n) { const o = [], N = p.length; for (let i = 0; i < N; i++) { const b = p[i], c = p[(i + 1) % N], a = b[2] ? b : p[(i + N - 1) % N], d = c[2] ? c : p[(i + 2) % N]; for (let j = 0; j < n; j++) { const t = j / n, f = (k) => 0.5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t * t + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t * t * t); o.push([f(0), f(1)]); } } return o; }
  // how far out from the beak a point lies, 0 at the beak and 1 on the edge: the growth lines are steps of it
  const reach = (p, B, x, y) => { let lo = 0, hi = 1; for (let i = 0; i < 14; i++) { const t = (lo + hi) / 2; if (inside(p, B[0] + (x - B[0]) / t, B[1] + (y - B[1]) / t)) hi = t; else lo = t; } return hi; };
  /* THE SCALLOP: a wide fan, fine ribs from the hinge to a softly notched edge, two flat ears */
  function scallop(px) { const R = K.CARD.scallop.ramps.shell, r = 0.05 * px, c = new Array(W * H).fill(null), cx = W / 2, cy = H / 2 + 0.03 * r, hinge = [0, -0.98], N = 17;
    const ears = [[[-0.52, -1.0], [0.0, -1.0], [0.0, -0.62], [-0.46, -0.66]], [[0.0, -1.0], [0.50, -1.0], [0.56, -0.92], [0.46, -0.66], [0.0, -0.62]]];
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const u = (x + 0.5 - cx) / r, v = (y + 0.5 - cy) / r, a = Math.atan2(u, v - hinge[1]), z = (a / 1.30 * 0.5 + 0.5) * N, k = z - Math.floor(z), d = Math.hypot(u, v - hinge[1]);
      // the fan: a circle that runs up to a point at the hinge, its edge in shallow scallops
      const edge = Math.min(Math.hypot(u, v), 9), rim = 0.985 - 0.03 * (Math.abs(k - 0.5) * 2) ** 3; const on = edge < rim && v > -0.98 + Math.max(0, Math.abs(u) - 0.08) * 0.60;
      if (on) { const far = d / 1.96; let t = 2; if (Math.hypot(u + 0.30, v + 0.20) < 0.52) t = 3; if (Math.hypot(u + 0.20, v + 0.22) > 0.98) t = 1; const g = 0.80; if (far > g && far < g + 1.15 / (1.96 * r)) t = Math.max(0, t - 1); else if (far > 0.42 && k < 1.05 / Math.max(2.2, d * r * 2.6 / N)) t = Math.max(0, t - 1); c[y * W + x] = R[t]; }
      else for (let e = 0; e < 2; e++) if (inside(ears[e], u, v)) c[y * W + x] = R[v < -0.93 ? 3 : e ? 1 : 2]; }
    return paint(D.tidy(c, W, H)); }
  /* THE SURF CLAM: a broad, blunt, rounded triangle, the beak just ahead of the middle, smooth, with a few growth lines and a thin brown skin at the edge */
  const CLAM = smooth([[-0.06, -0.70], [0.14, -0.665], [0.44, -0.44], [0.76, -0.12], [0.97, 0.20], [0.95, 0.42], [0.74, 0.57], [0.34, 0.665], [-0.10, 0.68], [-0.52, 0.62], [-0.86, 0.47], [-0.99, 0.24], [-0.90, -0.02], [-0.62, -0.32], [-0.30, -0.60]], 8);
  function clam(px) { const C = K.CARD.surfclam, R = C.ramps.shell, M = C.marks, r = 0.08 * px, c = new Array(W * H).fill(null), B = [-0.06, -0.62], one = 1 / r;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const u = (x + 0.5 - W / 2) / r, v = (y + 0.5 - H / 2) / r; if (!inside(CLAM, u, v)) continue; const q = reach(CLAM, B, u, v); let t = 2;
      if (((u + 0.26) / 0.52) ** 2 + ((v + 0.10) / 0.36) ** 2 < 1) t = 3; if (((u + 0.16) / 0.98) ** 2 + ((v + 0.16) / 0.72) ** 2 > 1) t = 1;
      for (const g of [0.36, 0.58, 0.76, 0.88]) if (v > -0.22 && q >= g && q - g < 1.25 * one / 0.9) t = Math.max(0, t - 1);
      c[y * W + x] = q > 1 - 2.4 * one && v > 0.02 ? M.edge : R[t]; }
    return paint(D.tidy(c, W, H)); }
  /* THE LOBSTER, seen from above and a little to one side, head to the left: the thick crusher and the slim cutter */
  function lobster(px, hen) { const z = px / 32, b = root.Lobster2.build(105, 'plate', 0, { hen, zoom: z }), CARD = K.CARD.lobster, cam = D.camera(6), all = [];
    for (const f of b.F) for (const v of f.v) all.push(D.project(v, cam, 0, 0, z)); for (const f of b.feelers) for (const v of f) all.push(D.project(v, cam, 0, 0, z)); const lo = [0, 1].map((k) => Math.min(...all.map((p) => p[k]))), hi = [0, 1].map((k) => Math.max(...all.map((p) => p[k]))), cx = W / 2 - (lo[0] + hi[0]) / 2, cy = H / 2 - (lo[1] + hi[1]) / 2;
    const q = S.paint(b.F, { w: W, h: H, cx, cy, dir: 6, zoom: z, cover: 0.5 }), c = new Array(W * H).fill(null), at = (p) => D.project(p, cam, cx, cy, z), big = px > 250;
    const dot = (x, y, v) => { if (x >= 0 && y >= 0 && x < W && y < H && !q[y * W + x]) c[y * W + x] = v; };
    for (const l of b.legs) { const pt = []; D.line([at(l.a), at(l.k), at(l.f)], (x, y) => pt.push([x, y])); const n = pt.length; pt.forEach(([x, y], i) => { dot(x, y, CARD.ramps.leg[2]); if (big && i < n * 0.72) dot(x, y + 1, CARD.ramps.leg[1]); }); }
    for (const f of b.feelers) { const pt = []; D.line(f.map(at), (x, y) => pt.push([x, y])); pt.forEach(([x, y]) => dot(x, y, CARD.ramps.feeler[big ? 0 : 2])); }
    q.forEach((p, i) => { if (!p) return; const claw = p.part.startsWith('claw') || p.part === 'arm', R = p.part === 'eggs' ? root.CrustDraw2.EGGS : claw ? CARD.ramps.claw : CARD.ramps.shell; c[i] = R[p.part === 'eggs' ? Math.max(0, Math.min(3, Math.round(p.tone - 0.4))) : Math.max(1, Math.min(4, Math.round(p.tone + (claw ? 0 : 0.1))))]; });
    // the eggs are a mass of grains: short strokes one tone up, in rows
    if (hen) for (let y = 0; y < H; y++) for (let x = 0; x < W - 1; x++) { const i = y * W + x; if (q[i] && q[i + 1] && q[i].part === 'eggs' && q[i + 1].part === 'eggs' && y % 2 === 0 && (x + y) % 4 === 0) c[i] = c[i + 1] = root.CrustDraw2.EGGS[3]; }
    if (big) for (const e of b.eyes) { const p = at(e); for (let y = 0; y < 2; y++) for (let x = 0; x < 2; x++) c[(Math.floor(p[1]) + y) * W + Math.floor(p[0]) + x] = CARD.marks.eye; }
    return paint(D.tidy(c, W, H)); }
  // the flounder: the rig's own plate, turned half about on the table.  A right-eyed fish with her head to the right has her back's edge on top
  function flounder(px) { const a = X.plateDetail('flounder', px / 32).rgba, o = new Uint8ClampedArray(W * H * 4); for (let i = 0; i < W * H; i++) o.set(a.subarray((W * H - 1 - i) * 4, (W * H - i) * 4), i * 4); return o; }
  const DRAW = { lobster: (p) => lobster(p, false), lobster_hen: (p) => lobster(p, true), sea_scallop: scallop, atlantic_surf_clam: clam, flounder };
  root.Plates2 = { W, H, P, NAMES: Object.keys(DRAW), render: (n, large) => DRAW[n](P[n === 'lobster_hen' ? 'lobster' : n][large ? 1 : 0]) };
})(typeof globalThis !== 'undefined' ? globalThis : this);