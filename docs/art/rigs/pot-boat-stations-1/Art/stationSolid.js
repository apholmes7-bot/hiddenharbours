/* STATION SOLID: a small pen and a small painter for what stands on a working deck.
   The pen writes flat faces in metres.  The painter turns them into flat stepped tones: 32 pixels to the metre, the camera at 40 degrees,
   the same light, gain and bias as the boats and the deck gear, one tone a face, no outline, no dither, and a last pass that leaves no
   pixel standing alone.
     frame   +x to the worker's right, +y the way the worker faces, +z up, the ground at 0
     yaw     degrees clockwise, seen from above, that the thing is turned on the picture (0: +y points up the picture)
   A face is { v:[[x,y,z],...], mat, b, db, part }: b moves its tone by steps, db brings it that much nearer when two faces share a place.
   Exposes globalThis.StationSolid. */
(function (root) {
  'use strict';
  const S = 32, DEG = Math.PI / 180, ELEV = 40, SE = Math.sin(ELEV * DEG), CE = Math.cos(ELEV * DEG), GAIN = 3.0, BIAS = 2.7, EDGE = 0.30;
  const LN = (() => { const v = [-0.42, 0.72, 0.52], m = Math.hypot(...v); return v.map((c) => c / m); })();
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], mul = (a, s) => [a[0] * s, a[1] * s, a[2] * s];
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], unit = (a) => { const m = Math.hypot(...a) || 1; return mul(a, 1 / m); };
  const normal = (v) => { for (let i = 2; i < v.length; i++) { const n = cross(sub(v[1], v[0]), sub(v[i], v[0])); if (Math.hypot(...n) > 1e-12) return unit(n); } return [0, 0, 1]; };
  const facing = (v, n) => (dot(normal(v), n) < 0 ? v.slice().reverse() : v);

  /* ---- the pen ---- */
  function pen() {
    const F = [], P = { F, part: 'piece' };
    const face = P.face = (v, mat, b, n, o) => { F.push(Object.assign({ v: n ? facing(v, n) : v, mat, b: b || 0, db: 0, part: P.part }, o || {})); return P; };
    /* a box between two corners; top: another material for its upper face; bt: another tone step for it */
    P.box = (x0, x1, y0, y1, z0, z1, mat, b, o) => { o = o || {}; const e = Object.assign({}, o); delete e.top; delete e.bt; delete e.foot;
      face([[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], o.top || mat, o.bt == null ? b : o.bt, [0, 0, 1], e); if (o.foot) face([[x0, y0, z0], [x1, y0, z0], [x1, y1, z0], [x0, y1, z0]], mat, b, [0, 0, -1], e);
      face([[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]], mat, b, [0, -1, 0], e); face([[x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1]], mat, b, [0, 1, 0], e);
      face([[x0, y0, z0], [x0, y1, z0], [x0, y1, z1], [x0, y0, z1]], mat, b, [-1, 0, 0], e); face([[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]], mat, b, [1, 0, 0], e); return P; };
    /* an open box: four walls t thick, the inside in its own material, a rim */
    P.tray = (x0, x1, y0, y1, z0, z1, t, mat, inside, b, bi) => { const a = [x0 + t, x1 - t, y0 + t, y1 - t]; b = b || 0; bi = bi || 0;
      face([[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]], mat, b, [0, -1, 0]); face([[x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1]], mat, b, [0, 1, 0]); face([[x0, y0, z0], [x0, y1, z0], [x0, y1, z1], [x0, y0, z1]], mat, b, [-1, 0, 0]); face([[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]], mat, b, [1, 0, 0]);
      const o = [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], i = [[a[0], a[2]], [a[1], a[2]], [a[1], a[3]], [a[0], a[3]]]; for (let k = 0; k < 4; k++) { const j = (k + 1) % 4; face([[...o[k], z1], [...o[j], z1], [...i[j], z1], [...i[k], z1]], mat, b, [0, 0, 1]); }
      const zf = z0 + 0.012; face([[a[0], a[2], zf], [a[1], a[2], zf], [a[1], a[3], zf], [a[0], a[3], zf]], inside, bi, [0, 0, 1]); face([[a[0], a[2], zf], [a[1], a[2], zf], [a[1], a[2], z1], [a[0], a[2], z1]], inside, bi, [0, 1, 0]); face([[a[0], a[3], zf], [a[1], a[3], zf], [a[1], a[3], z1], [a[0], a[3], z1]], inside, bi, [0, -1, 0]);
      face([[a[0], a[2], zf], [a[0], a[3], zf], [a[0], a[3], z1], [a[0], a[2], z1]], inside, bi, [1, 0, 0]); face([[a[1], a[2], zf], [a[1], a[3], zf], [a[1], a[3], z1], [a[1], a[2], z1]], inside, bi, [-1, 0, 0]); return P; };
    /* an n-sided bar from A to B */
    P.rod = (A, B, r, mat, b, n, o) => { n = n || 4; const ax = unit(sub(B, A)), up = Math.abs(ax[2]) > 0.9 ? [0, 1, 0] : [0, 0, 1], e1 = unit(cross(ax, up)), e2 = cross(e1, ax), R = r * (n === 4 ? Math.SQRT2 : 1), loop = (p) => Array.from({ length: n }, (_, k) => { const a = 2 * Math.PI * (k + 0.5) / n; return add(p, add(mul(e1, R * Math.cos(a)), mul(e2, R * Math.sin(a)))); }), p = loop(A), q = loop(B);
      const e = Object.assign({}, r <= 0.02 ? { one: true } : {}, o); for (let k = 0; k < n; k++) { const j = (k + 1) % n; face([p[k], p[j], q[j], q[k]], mat, b, sub(mul(add(p[k], p[j]), 0.5), A), e); } face(q, mat, b, ax, e); face(p, mat, b, mul(ax, -1), e); return P; };
    /* an upright round thing; r1 its radius at the top.  o.open: its inside, { mat, b, z, fill, fb }: how deep one sees and what lies there */
    P.drum = (x, y, z0, z1, r0, r1, mat, b, n, o) => { o = o || {}; n = n || 12; const ring = (r, z) => Array.from({ length: n }, (_, k) => { const a = 2 * Math.PI * (k + 0.5) / n; return [x + r * Math.cos(a), y + r * Math.sin(a), z]; }), a = ring(r0, z0), c = ring(r1, z1);
      for (let k = 0; k < n; k++) { const j = (k + 1) % n; face([a[k], a[j], c[j], c[k]], mat, b, sub(mul(add(a[k], a[j]), 0.5), [x, y, z0])); }
      if (!o.open) return face(c, o.top || mat, o.bt == null ? b : o.bt, [0, 0, 1]); const w = o.wall || 0.03, i1 = ring(r1 - w, z1), i0 = ring(r1 - w, o.open.z);
      for (let k = 0; k < n; k++) { const j = (k + 1) % n; face([c[k], c[j], i1[j], i1[k]], o.rim || mat, o.br || 0, [0, 0, 1]); face([i1[k], i1[j], i0[j], i0[k]], o.open.mat, o.open.b || 0, sub([x, y, z1], mul(add(i1[k], i1[j]), 0.5))); }
      return face(i0, o.open.fill || o.open.mat, o.open.fb || 0, [0, 0, 1]); };
    P.line = (pts, r, mat, b, o) => { for (let i = 1; i < pts.length; i++) P.rod(pts[i - 1], pts[i], r, mat, b, 4, o); return P; };
    /* put faces in through f; a face that brings its own normal has that turned with it */
    P.put = (faces, f, more) => { const o = f([0, 0, 0]); for (const q of faces) F.push(Object.assign({}, q, { v: q.v.map(f) }, q.n ? { n: sub(f(q.n), o) } : {}, more || {})); return P; };
    return P;
  }

  /* ---- moving faces ---- */
  /* turn clockwise by deg, then move */
  const mover = (deg, at) => { const c = Math.cos(deg * DEG), s = Math.sin(deg * DEG), p = at || [0, 0, 0]; return ([x, y, z]) => [x * c + y * s + p[0], -x * s + y * c + p[1], z + p[2]]; };
  const move = (F, deg, at) => { const m = mover(deg, at), t = mover(deg); return F.map((f) => Object.assign({}, f, { v: f.v.map(m) }, f.n ? { n: t(f.n) } : {})); };
  /* what of the faces is above z: a pot half out of the water is cut where the water stands */
  const above = (F, z) => F.flatMap((f) => { if (f.v.every((p) => p[2] >= z)) return [f]; const v = []; f.v.forEach((a, i) => { const b = f.v[(i + 1) % f.v.length], t = (z - a[2]) / ((b[2] - a[2]) || 1); if (a[2] >= z) v.push(a); if ((a[2] >= z) !== (b[2] >= z)) v.push(a.map((q, k) => q + (b[k] - q) * t)); }); return v.length < 3 ? [] : [Object.assign({}, f, { v, n: f.n || normal(f.v) })]; });

  /* ---- the painter ---- */
  const cam = (yaw) => ({ c: Math.cos((yaw || 0) * DEG), s: Math.sin((yaw || 0) * DEG) });
  const place = (p, B) => { const x = p[0] * B.c + p[1] * B.s, y = -p[0] * B.s + p[1] * B.c; return { sx: x * S, sy: -(y * SE + p[2] * CE) * S, d: y * CE - p[2] * SE }; };
  /* materials: { ramp, off, fine } fine: a ramp of another length than five read on the five-step scale, as the turntable reads it */
  const step = (f, M, B) => { const n = f.n || normal(f.v), nx = n[0] * B.c + n[1] * B.s, ny = -n[0] * B.s + n[1] * B.c, nz = n[2]; const sh = f.one ? 0.35 : nx * LN[0] + (ny * SE + nz * CE) * LN[1] + (-ny * CE + nz * SE) * LN[2];
    let t = sh * GAIN + BIAS + (f.b || 0); if (M.fine) t = t * (M.ramp.length - 1) / 4; return Math.max(0, Math.min(M.ramp.length - 1, Math.floor(t + 0.5) + (M.off || 0))); };
  /* A pixel is 4 by 4 samples; it is drawn when 6 of them are covered and takes the material and tone most of them show, so a thin board stays a
     clean line and never a broken one.   o: { W, H, cx, cy, yaw }  ->  { W, H, rgba, dep, part, col }   dep: each pixel's depth (Infinity where empty) */
  const N = 4;
  function paint(F, MATS, o) {
    const W = o.W, H = o.H, w = W * N, h = H * N, B = cam(o.yaw), zb = new Float32Array(w * h).fill(Infinity), id = new Int32Array(w * h).fill(-1), info = [];
    F.forEach((f, k) => { const M = MATS[f.mat]; if (!M) throw new Error('no material ' + f.mat); info.push({ M, i: step(f, M, B), f }); const q = f.v.map((p) => { const r = place(p, B); return [(r.sx + o.cx) * N, (r.sy + o.cy) * N, r.d]; }), db = f.db || 0;
      for (let t = 1; t + 1 < q.length; t++) { const a = q[0], b = q[t], c = q[t + 1], ar = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]); if (Math.abs(ar) < 1e-6) continue;
        const x0 = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]))), x1 = Math.min(w - 1, Math.ceil(Math.max(a[0], b[0], c[0]))), y0 = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]))), y1 = Math.min(h - 1, Math.ceil(Math.max(a[1], b[1], c[1])));
        for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = x + 0.5, py = y + 0.5, u = ((b[0] - px) * (c[1] - py) - (c[0] - px) * (b[1] - py)) / ar, v = ((c[0] - px) * (a[1] - py) - (a[0] - px) * (c[1] - py)) / ar, e = 1 - u - v; if (u < -1e-6 || v < -1e-6 || e < -1e-6) continue;
          const d = u * a[2] + v * b[2] + e * c[2] - db, i = y * w + x; if (d < zb[i] - 1e-9) { zb[i] = d; id[i] = k; } } } });
    const tone = new Int8Array(W * H).fill(-1), ramp = new Array(W * H).fill(null), part = new Array(W * H).fill(null), face = new Int32Array(W * H).fill(-1), dep = new Float32Array(W * H).fill(Infinity);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const votes = new Map(); let n = 0; for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { const k = id[(y * N + j) * w + x * N + i]; if (k < 0) continue; n++; const q = info[k], key = q.f.mat + '|' + q.i + '|' + q.f.part, e = votes.get(key) || { n: 0, d: 0, k }; e.n += q.f.w || 1; e.c = (e.c || 0) + 1; e.d += zb[(y * N + j) * w + x * N + i]; votes.set(key, e); }
      if (n < (o.cover || 6)) continue; let best = null; for (const e of votes.values()) if (!best || e.n > best.n) best = e; const i = y * W + x, q = info[best.k]; tone[i] = q.i; ramp[i] = q.M.ramp; part[i] = q.f.part; face[i] = best.k; dep[i] = best.d / best.c; }
    const src = tone.slice();   // the farther side of a big step in depth goes two tones down
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (face[i] < 0) continue; for (const [dx, dy] of [[1, 0], [0, 1]]) { if (x + dx >= W || y + dy >= H) continue; const j = (y + dy) * W + x + dx; if (face[j] < 0) continue; if (Math.abs(dep[i] - dep[j]) > EDGE) { const far = dep[i] > dep[j] ? i : j; if (!info[face[far]].f.plain) tone[far] = Math.max(0, src[far] - 2); } } }
    const col = new Array(W * H).fill(null); for (let i = 0; i < W * H; i++) if (ramp[i]) col[i] = ramp[i][tone[i]];
    if (o.tidy !== false) tidy(col, W, H);
    const rgba = new Uint8ClampedArray(W * H * 4); for (let i = 0; i < W * H; i++) { if (!col[i]) { dep[i] = Infinity; part[i] = null; continue; } const n = parseInt(col[i].slice(1), 16); rgba[i * 4] = n >> 16; rgba[i * 4 + 1] = (n >> 8) & 255; rgba[i * 4 + 2] = n & 255; rgba[i * 4 + 3] = 255; }
    return { W, H, rgba, dep, part, col };
  }
  const NB = [[0, -1], [-1, 0], [1, 0], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]];
  /* no pixel alone: one that none of its eight neighbours matches takes the tone most of them have; one with no neighbour goes */
  function tidy(c, W, H) { for (let pass = 0; pass < 6; pass++) { const s = c.slice(); let moved = 0; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, q = s[i]; if (!q) continue; let lone = true, best = null, bn = 0; const n = {}; for (const [dx, dy] of NB) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const p = s[Y * W + X]; if (!p) continue; if (p === q) { lone = false; break; } const k = (n[p] = (n[p] || 0) + 1); if (k > bn) { bn = k; best = p; } } if (lone) { c[i] = best; moved++; } } if (!moved) break; } return c; }
  const alone = (c, W, H) => { const o = []; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const q = c[y * W + x]; if (q && !NB.some(([dx, dy]) => x + dx >= 0 && y + dy >= 0 && x + dx < W && y + dy < H && c[(y + dy) * W + x + dx] === q)) o.push([x, y]); } return o; };
  root.StationSolid = { S, ELEV, SE, CE, GAIN, BIAS, LN, EDGE, pen, above, move, mover, paint, place, cam, normal, facing, tidy, alone, v: { add, sub, mul, dot, cross, unit } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
