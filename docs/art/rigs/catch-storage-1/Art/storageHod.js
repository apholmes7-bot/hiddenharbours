/* CATCH STORAGE, THE CLAM HOD: clamHodRig.js's basket, 0.42 x 0.30 x 0.20 m with its taper, wire and ash grip, drawn again in clean
   straight lines, one pixel thick, never a checker.  The game lays back, heap, front in that order, so the heap is a picture of its own.
     StorageHod.back(dir), .front(dir)   40 x 40, the ground at (20,30)
     CatchContainers.hod                 the heap: seen over the rim and through the near wires
   dir turns counter-clockwise like every container here; the hod's sheet counts the other way, so its row r is dir (8 - r) % 8.
   Loads after catchFill.js.  Exposes globalThis.StorageHod. */
(function (root) {
  'use strict';
  const F = root.StorageFaces, W = 40, H = 40, CX = 20, CY = 30, LX = 0.21, LY = 0.15, HZ = 0.20, Z0 = 0.02, T = 0.03, GZ = HZ + 0.17;
  const WIRE = { rim: '#c3ced2', near: '#8f9ca3', mid: '#76828a', far: '#5c666d', foot: '#6b767d' }, WOOD = ['#5e4630', '#8a6a48'];
  const at = (k, z) => { const t = T * (1 - (z - Z0) / (HZ - Z0)); return [(LX - t) * k[0], (LY - t) * k[1], z]; }, C = [[-1, -1], [1, -1], [1, 1], [-1, 1]];
  const px = (p, B) => { const q = F.project(p, B, CX, CY); return [Math.round(q[0] - 0.5), Math.round(q[1] - 0.5)]; };
  function layer(dir, front) {
    const B = F.cam(dir), rgba = new Uint8ClampedArray(W * H * 4), put = (c) => (x, y) => { if (x >= 0 && y >= 0 && x < W && y < H) F.put(rgba, y * W + x, c); }, L = (a, b, c) => F.line([px(a, B), px(b, B)], put(c));
    const sides = [[0, 1], [1, 2], [2, 3], [3, 0]].map(([a, b]) => { const m = [(C[a][0] + C[b][0]) / 2, (C[a][1] + C[b][1]) / 2], y = m[0] * B.s + m[1] * B.c; return { a: C[a], b: C[b], near: y < -0.01, side: Math.abs(y) < 0.01 }; });
    const mid = (s, t) => [s.a[0] + (s.b[0] - s.a[0]) * t, s.a[1] + (s.b[1] - s.a[1]) * t];
    for (const s of sides) { const near = s.near; if (near !== front && !(s.side && !front)) continue; const c = near ? WIRE.near : WIRE.far;
      const long = Math.abs(s.a[0] - s.b[0]) > 1, ribs = long ? [1 / 3, 2 / 3] : [1 / 2];
      for (const t of ribs) { const k = mid(s, t); L(at(k, Z0), at(k, HZ), near ? WIRE.mid : WIRE.far); }
      L(at(s.a, Z0), at(s.b, Z0), near ? WIRE.foot : WIRE.far); }
    for (const k of C) { const y = k[0] * LX * B.s + k[1] * LY * B.c, near = sides.some((s) => s.near && (s.a === k || s.b === k)); if (near === front) L(at(k, Z0), at(k, HZ), front ? WIRE.near : WIRE.far); }
    for (const s of sides) if ((s.near && front) || (!s.near && !front)) L(at(s.a, HZ), at(s.b, HZ), front ? WIRE.rim : WIRE.near);
    if (front) { for (const sx of [-1, 1]) { L([sx * LX, 0, HZ], [sx * LX * 0.8, 0, HZ + 0.11], WIRE.near); L([sx * LX * 0.8, 0, HZ + 0.11], [sx * 0.07, 0, GZ], WIRE.near); }
      const a = px([-0.075, 0, GZ], B), b = px([0.075, 0, GZ], B); F.line([a, b], put(WOOD[1])); F.line([[a[0], a[1] + 1], [b[0], b[1] + 1]], put(WOOD[0])); }
    return rgba;
  }
  const poly = (k, z) => C.map((c) => at([c[0] * k, c[1] * k], z));
  function hull(p) { const s = p.slice().sort((a, b) => a[0] - b[0] || a[1] - b[1]), half = (l) => { const o = []; for (const q of l) { while (o.length > 1 && (o[o.length - 1][0] - o[o.length - 2][0]) * (q[1] - o[o.length - 2][1]) - (o[o.length - 1][1] - o[o.length - 2][1]) * (q[0] - o[o.length - 2][0]) <= 0) o.pop(); o.push(q); } return o.slice(0, -1); }; return half(s).concat(half(s.reverse())); }
  const inside = (h, x, y) => h.every((a, i) => { const b = h[(i + 1) % h.length]; return (b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0]) >= -1e-6; });
  const memo = {};
  /* the heap as it is seen: everything between the floor and the surface; at brim a round mound over the rim */
  function solid(step, dir) { const key = step + '|' + dir; if (memo[key]) return memo[key]; const B = F.cam(dir), pr = (l) => l.map((p) => F.project(p, B, CX, CY)); const pts = [], ring = (k, z) => { for (let i = 0; i < 16; i++) { const t = i * Math.PI / 8; pts.push(F.project([Math.cos(t) * k * LX, Math.sin(t) * k * LY, z], B, CX, CY)); } };
    // few: a low heap on the floor; then the floor is covered; then to the rim; then a round mound over it
    if (step === 0) { ring(0.6, Z0); ring(0.34, 0.075); } else { pts.push(...pr(poly(0.93, Z0)), ...pr(poly(0.93, [0, 0.045, 0.115, 0.165][step]))); if (step === 1) ring(0.5, 0.085); if (step === 2) ring(0.5, 0.15); if (step === 3) { ring(0.86, 0.23); ring(0.5, 0.295); } }
    const h = hull(pts), m = new Uint8Array(W * H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (inside(h, x + 0.5, y + 0.5)) m[y * W + x] = 1; return (memo[key] = m); }
  const views = [];
  const c = { id: 'hod', W, H, cx: CX, cy: CY, steps: ['few', 'half', 'full', 'brim'], half: [LX * 0.9, LY * 0.9], gap: 0.062, share: [1, 1, 1, 1], floor: Z0, loose: 3, looks: ['clam', 'mussel', 'oyster', 'shell'], target: [1, 1, 1, 1], airy: true,
    surface: (s) => [0.03, 0.07, 0.14, 0.23][s], zone: (s, d) => { const m = solid(s, d); return (x, y) => m[y * W + x]; }, solid,
    view: (d) => views[d] || (views[d] = { w: W, h: H, rgba: new Uint8ClampedArray(W * H * 4), part: Array.from(solid(3, d), (v) => (v ? 'in' : null)) }),
    // under the shells no ground shows through the heap: the dark inside under pale clams, else a dark tone of the shells' own card
    bed: (rgba, v, d, n, laid) => { const m = solid(n, d), k = laid.length ? laid[0].k : 'clam', col = k === 'clam' || laid.some((a) => a.k === 'clam') ? '#3a434a' : root.StorageAnimals.CARD[k].ramps.shell[k === 'mussel' ? 0 : 1]; for (let i = 0; i < W * H; i++) if (m[i]) F.put(rgba, i, col); } };
  root.CatchContainers.hod = c; root.StorageHod = { W, H, cx: CX, cy: CY, back: (d) => layer(d, false), front: (d) => layer(d, true), dims: { l: 2 * LX, w: 2 * LY, h: HZ }, container: c };
})(typeof globalThis !== 'undefined' ? globalThis : this);
