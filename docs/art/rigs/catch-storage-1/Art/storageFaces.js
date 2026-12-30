/* CATCH STORAGE, FACES: flat faces to pixels, for every container this kit draws itself.
   A face is { v: four points in metres (a triangle repeats its last), n: outward, mat, tone: steps added to the light, part }.
   x to the right, y away from the viewer at dir 0, z up; dir turns the thing counter-clockwise, 45 degrees a step, as the pail rig does.
   32 px = 1 m, camera 40 degrees, light from the upper left.  tone step = round(light x 3 + 2.7 + tone), 0 to 4: the fleet's law.
   A pixel is covered when 6 of its 16 samples are, and takes the commonest colour among them.  No outline, no dither.
   Exposes globalThis.StorageFaces. */
(function (root) {
  'use strict';
  const S = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), GAIN = 3, BIAS = 2.7;
  const L = (() => { const v = [-0.42, 0.72, 0.52], m = Math.hypot(...v); return v.map((c) => c / m); })();
  const cam = (dir, step) => { const t = dir * Math.PI / 4; return { c: Math.cos(t), s: Math.sin(t), se: step || SE, ce: CE }; };
  function project(p, B, cx, cy) { const x = p[0] * B.c - p[1] * B.s, y = p[0] * B.s + p[1] * B.c; return [cx + x * S, cy - (y * B.se + p[2] * B.ce) * S, y * B.ce - p[2] * B.se]; }
  function normal(v) { const a = v[0], b = v[1], c = v[2], u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], w = [c[0] - a[0], c[1] - a[1], c[2] - a[2]], n = [u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0]], m = Math.hypot(...n) || 1; return n.map((q) => q / m); }
  function light(n, B) { const x = n[0] * B.c - n[1] * B.s, y = n[0] * B.s + n[1] * B.c, z = n[2]; return x * L[0] + (y * SE + z * CE) * L[1] + (-y * CE + z * SE) * L[2]; }
  const toneOf = (f, B) => Math.max(0, Math.min(4, Math.round(light(f.n, B) * GAIN + BIAS + (f.tone || 0))));
  const quad = (a, b, c, d, mat, tone, part, o) => { const v = [a, b, c, d]; return Object.assign({ v, n: normal(v), mat, tone: tone || 0, part: part || mat }, o || {}); };
  // the bail's and the hod's wires: straight one pixel lines between the points, never a checker
  function line(pts, put) { for (let i = 0; i + 1 < pts.length; i++) { let [x0, y0] = pts[i], [x1, y1] = pts[i + 1]; const n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0)); for (let k = 0; k <= n; k++) put(Math.round(x0 + (x1 - x0) * k / (n || 1)), Math.round(y0 + (y1 - y0) * k / (n || 1)), i, n ? k / n : 0); } }
  /* paint(faces, mats, { w, h, cx, cy, dir, step }) -> { rgba, part, depth }: part names the face each pixel shows */
  function paint(faces, mats, o) {
    const B = cam(o.dir || 0, o.step), N = 4, W = o.w * N, H = o.h * N, z = new Float64Array(W * H).fill(1e9), id = new Int32Array(W * H).fill(-1);
    faces.forEach((f, fi) => {
      if (f.sheet === false) return;
      const p = f.v.map((q) => project(q, B, o.cx, o.cy)); 
      const toEye = f.n[0] * B.s + f.n[1] * B.c, facing = -toEye * B.ce + f.n[2] * B.se; if (facing <= 1e-6 && !f.twoSided) return;
      for (const [a, b, c] of [[p[0], p[1], p[2]], [p[0], p[2], p[3]]]) {
        const area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]); if (Math.abs(area) < 1e-9) continue;
        const x0 = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]) * N)), x1 = Math.min(W - 1, Math.ceil(Math.max(a[0], b[0], c[0]) * N)), y0 = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]) * N)), y1 = Math.min(H - 1, Math.ceil(Math.max(a[1], b[1], c[1]) * N));
        for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = (x + 0.5) / N, py = (y + 0.5) / N;
          const u = ((b[0] - px) * (c[1] - py) - (c[0] - px) * (b[1] - py)) / area, v = ((c[0] - px) * (a[1] - py) - (a[0] - px) * (c[1] - py)) / area, t = 1 - u - v; if (u < -1e-9 || v < -1e-9 || t < -1e-9) continue;
          const d = u * a[2] + v * b[2] + t * c[2] - (f.edge || 0), i = y * W + x; if (d < z[i] - 1e-9) { z[i] = d; id[i] = fi; } } } });
    const rgba = new Uint8ClampedArray(o.w * o.h * 4), part = new Array(o.w * o.h).fill(null);
    for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const votes = new Map(); let n = 0;
      for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) { const f = id[(y * N + j) * W + x * N + i]; if (f < 0) continue; n++; const F = faces[f], k = F.mat + '|' + toneOf(F, B) + '|' + F.part, w = F.weight || 1; votes.set(k, (votes.get(k) || 0) + w); }
      if (n < (o.cover || 6)) continue; let best = null, bn = 0; for (const [k, c] of votes) if (c > bn) { bn = c; best = k; }
      const [m, t, p] = best.split('|'); put(rgba, y * o.w + x, mats[m][+t]); part[y * o.w + x] = p; }
    return { w: o.w, h: o.h, rgba, part };
  }
  function put(rgba, i, h) { rgba[i * 4] = parseInt(h.slice(1, 3), 16); rgba[i * 4 + 1] = parseInt(h.slice(3, 5), 16); rgba[i * 4 + 2] = parseInt(h.slice(5, 7), 16); rgba[i * 4 + 3] = 255; }
  root.StorageFaces = { S, SE, CE, cam, project, normal, light, toneOf, quad, line, paint, put, GAIN, BIAS, LIGHT: L };
})(typeof globalThis !== 'undefined' ? globalThis : this);
