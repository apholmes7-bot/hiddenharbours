/* SOLID PARTS: an animal as a handful of simple solids, measured in metres, turned into flat stepped tones at 32 pixels to the metre.
   Each part is a domed plate (an outline seen from above, thick in the middle) or a tapering bar.  A pixel is drawn when enough of it
   is covered and takes one tone from the part that weighs most in it, so a small animal stays a few clean shapes.  Legs and feelers are
   lines one pixel wide, laid behind the body.   +x the animal's right, +y ahead, z up, the ground at 0.
   Uses PixelDraw's camera, light and tidy (sea-life-shell-1).   Exposes globalThis.SolidParts. */
(function (root) {
  'use strict';
  const D = root.PixelDraw, N = root.CrustBodies.normal, SUB = 8;
  const centre = (v) => v.reduce((a, p) => [a[0] + p[0] / v.length, a[1] + p[1] / v.length, a[2] + p[2] / v.length], [0, 0, 0]);
  function face(F, v, ref, part, o) { if (v.length === 3) v = [v[0], v[1], v[2], v[2]]; const n = N(v), c = centre(v); if (!(Math.hypot(...n) > 0.5)) return;
    if (n[0] * (c[0] - ref[0]) + n[1] * (c[1] - ref[1]) + n[2] * (c[2] - ref[2]) < 0) v = v[2] === v[3] ? [v[0], v[2], v[1], v[1]] : [v[0], v[3], v[2], v[1]];
    F.push(Object.assign({ v, part, off: 0, w: 1 }, o)); }
  const both = (half) => half.concat(half.slice().reverse().filter(([x]) => x !== 0).map(([x, y]) => [-x, y]));   // the right half of an outline, front to back
  /* a domed plate: out, its outline; z0 z1, its foot and its crown; o.in, how far in the crown starts; o.rim, the height of the widest edge */
  function dome(F, out, z0, z1, xf, part, o) { o = o || {}; const k = o.in == null ? 0.55 : o.in, r = z0 + (z1 - z0) * (o.rim == null ? 0.45 : o.rim), n = out.length, cx = out.reduce((a, p) => a + p[0], 0) / n, cy = out.reduce((a, p) => a + p[1], 0) / n;
    const ring = (s, z) => out.map(([x, y]) => xf([cx + (x - cx) * s, cy + (y - cy) * s, z])), rim = ring(1, r), top = ring(k, z1), low = ring(0.8, z0), ref = xf([cx, cy, r]), q = { w: o.w || 1 };
    for (let i = 0; i < n; i++) { const j = (i + 1) % n; face(F, [rim[i], rim[j], top[j], top[i]], ref, part, Object.assign({}, q, { off: o.off || 0 })); face(F, [rim[i], rim[j], low[j], low[i]], ref, part, Object.assign({}, q, { off: (o.off || 0) - 1 })); }
    const tc = xf([cx, cy, z1]); for (let i = 0; i < n; i++) face(F, [top[i], top[(i + 1) % n], tc], ref, part, Object.assign({}, q, { off: o.off || 0 })); }
  // a bar from a to b with a square section, ra and rb half its width at the ends
  function bar(F, a, b, ra, rb, part, o) { const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = Math.hypot(...d) || 1, u = d.map((v) => v / l); let s = [u[1], -u[0], 0]; const m = Math.hypot(...s) || 1; s = m < 1e-6 ? [1, 0, 0] : s.map((v) => v / m); const t = [s[1] * u[2] - s[2] * u[1], s[2] * u[0] - s[0] * u[2], s[0] * u[1] - s[1] * u[0]];
    const ring = (p, r) => [[1, 1], [1, -1], [-1, -1], [-1, 1]].map(([i, j]) => p.map((v, k) => v + (s[k] * i + t[k] * j) * r)), A = ring(a, ra), B = ring(b, rb), ref = centre([a, b]); for (let i = 0; i < 4; i++) face(F, [A[i], A[(i + 1) % 4], B[(i + 1) % 4], B[i]], ref, part, o); face(F, B, ref, part, o); face(F, A, ref, part, o); }
  /* solids -> { part, tone } a pixel.  o: { w, h, cx, cy, dir, zoom, cover } */
  function paint(F, o) { const W = o.w, H = o.h, w = W * SUB, h = H * SUB, B = D.camera(o.dir || 0), zb = new Float32Array(w * h).fill(Infinity), id = new Int32Array(w * h).fill(-1), info = [];
    for (const f of F) { const n = N(f.v); if (!D.seen(n, B)) continue; const q = f.v.map((p) => { const r = D.project(p, B, o.cx, o.cy, o.zoom); return [r[0] * SUB, r[1] * SUB, r[2]]; }), k = info.length; info.push({ part: f.part, w: f.w, t: D.shade(n, B) * D.GAIN + D.BIAS + f.off });
      for (const [a, b, c] of f.v[2] === f.v[3] ? [[q[0], q[1], q[2]]] : [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]) { const ar = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]); if (Math.abs(ar) < 1e-9) continue;
        const x0 = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]))), x1 = Math.min(w - 1, Math.ceil(Math.max(a[0], b[0], c[0]))), y0 = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]))), y1 = Math.min(h - 1, Math.ceil(Math.max(a[1], b[1], c[1])));
        for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = x + 0.5, py = y + 0.5, u = ((b[0] - px) * (c[1] - py) - (c[0] - px) * (b[1] - py)) / ar, v = ((c[0] - px) * (a[1] - py) - (a[0] - px) * (c[1] - py)) / ar, t = 1 - u - v; if (u < 0 || v < 0 || t < 0) continue;
          const d = u * a[2] + v * b[2] + t * c[2], i = y * w + x; if (d < zb[i]) { zb[i] = d; id[i] = k; } } } }
    const px = new Array(W * H).fill(null), need = (o.cover == null ? 0.42 : o.cover) * SUB * SUB;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const sum = {}; let n = 0; for (let j = 0; j < SUB; j++) for (let i = 0; i < SUB; i++) { const k = id[(y * SUB + j) * w + x * SUB + i]; if (k < 0) continue; n++; const f = info[k], e = sum[f.part] || (sum[f.part] = { part: f.part, n: 0, c: 0, t: 0 }); e.n += f.w; e.c++; e.t += f.t; }
      if (n < need) continue; let b = null; for (const k in sum) if (!b || sum[k].n > b.n) b = sum[k]; px[y * W + x] = { part: b.part, tone: b.t / b.c }; }
    return px; }
  root.SolidParts = { dome, bar, both, face, paint, centre };
})(typeof globalThis !== 'undefined' ? globalThis : this);
