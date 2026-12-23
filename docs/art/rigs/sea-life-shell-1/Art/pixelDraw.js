/* PIXEL DRAWING at 32 pixels to the metre, for animals 5 to 13 pixels long.
   A body of faces is looked at with the game's camera (40 degrees, eight headings clockwise from north).  Each pixel is
   sampled SUB x SUB times; it is drawn when enough of it is covered, and it takes ONE tone from the part that covers most
   of it.  So a small animal is a clean shape in a few flat tones and never a scatter of facets.  Legs and feelers are
   drawn afterwards as lines one pixel wide.  tidy() then removes any pixel that stands alone in its tone.
   Exposes globalThis.PixelDraw. */
(function (root) {
  'use strict';
  const S = 32, SUB = 8, DEG = Math.PI / 180, LIGHT = (() => { const v = [-0.42, 0.72, 0.52], m = Math.hypot(...v); return v.map((c) => c / m); })();
  const GAIN = 3.0, BIAS = 2.7;
  function camera(dir, elev) { const th = -dir * Math.PI / 4, e = (elev == null ? 40 : elev) * DEG; return { c: Math.cos(th), s: Math.sin(th), se: Math.sin(e), ce: Math.cos(e) }; }
  function project(p, B, cx, cy, scale) { const k = S * (scale || 1), x = p[0] * B.c - p[1] * B.s, y = p[0] * B.s + p[1] * B.c;
    return [cx + x * k, cy - (y * B.se + p[2] * B.ce) * k, y * B.ce - p[2] * B.se]; }
  function shade(n, B) { const x = n[0] * B.c - n[1] * B.s, y = n[0] * B.s + n[1] * B.c, z = n[2];
    return x * LIGHT[0] + (y * B.se + z * B.ce) * LIGHT[1] + (z * B.se - y * B.ce) * LIGHT[2]; }
  const seen = (n, B) => (n[0] * B.s + n[1] * B.c) * B.ce - n[2] * B.se < 0;                     // does the face look at the camera
  // faces -> { mat, tone, z } per pixel.  o: { w, h, cx, cy, dir, elev, scale, skip:{part:1}, cover, cut }
  function faces(F, o) {
    const W = o.w, H = o.h, w = W * SUB, h = H * SUB, B = camera(o.dir || 0, o.elev), N = root.CrustBodies.normal;
    const zb = new Float32Array(w * h).fill(Infinity), id = new Int32Array(w * h).fill(-1), info = [];
    for (const f of F) { if (o.skip && o.skip[f.part]) continue; const n = N(f.v); if (!seen(n, B)) continue;
      const q = f.v.map((p) => { const r = project(p, B, o.cx, o.cy, o.scale); return [r[0] * SUB, r[1] * SUB, r[2], p[2]]; });
      const k = info.length; info.push({ mat: f.mat, part: f.part, t: shade(n, B) * GAIN + BIAS + f.off });
      for (const [a, b, c] of f.v[2] === f.v[3] ? [[q[0], q[1], q[2]]] : [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]) {
        const ar = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1]); if (Math.abs(ar) < 1e-9) continue;
        const x0 = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]))), x1 = Math.min(w - 1, Math.ceil(Math.max(a[0], b[0], c[0])));
        const y0 = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]))), y1 = Math.min(h - 1, Math.ceil(Math.max(a[1], b[1], c[1])));
        for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = x + 0.5, py = y + 0.5;
          const u = ((b[0] - px) * (c[1] - py) - (c[0] - px) * (b[1] - py)) / ar, v = ((c[0] - px) * (a[1] - py) - (a[0] - px) * (c[1] - py)) / ar, t = 1 - u - v;
          if (u < 0 || v < 0 || t < 0) continue; if (o.cut != null && u * a[3] + v * b[3] + t * c[3] < o.cut) continue;
          const d = u * a[2] + v * b[2] + t * c[2] - f.db, i = y * w + x; if (d < zb[i]) { zb[i] = d; id[i] = k; } } } }
    const px = new Array(W * H).fill(null), need = o.cover == null ? 0.5 : o.cover;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const sum = {}; let n = 0, z = 0;
      for (let j = 0; j < SUB; j++) for (let i = 0; i < SUB; i++) { const q = (y * SUB + j) * w + x * SUB + i, k = id[q]; if (k < 0) continue; n++; z += zb[q];
        const f = info[k], e = sum[f.part] || (sum[f.part] = { part: f.part, mat: f.mat, n: 0, t: 0 }); e.n++; e.t += f.t; }
      if (!n || n < need * SUB * SUB) continue; let best = null; for (const k in sum) if (!best || sum[k].n > best.n) best = sum[k];
      px[y * W + x] = { part: best.part, mat: best.mat, tone: best.t / best.n, z: z / n }; }
    return px;
  }
  // a line one pixel wide through points on the picture; fn(x, y, step)
  function line(pts, fn) { let k = 0, last = null;
    for (let s = 0; s + 1 < pts.length; s++) { const a = pts[s], b = pts[s + 1], n = Math.max(1, Math.ceil(Math.max(Math.abs(b[0] - a[0]), Math.abs(b[1] - a[1])) * 4));
      for (let i = 0; i <= n; i++) { const x = Math.floor(a[0] + (b[0] - a[0]) * i / n), y = Math.floor(a[1] + (b[1] - a[1]) * i / n), key = x + ',' + y; if (key === last) continue; last = key; fn(x, y, k++, a[2] + (b[2] - a[2]) * i / n); } } }
  // drop the corner pixels of a stepped line, so that it is one pixel wide everywhere
  function thin(pix) { const out = pix.slice(); for (let i = 1; i + 1 < out.length; i++) { const a = out[i - 1], b = out[i + 1]; if (Math.abs(a[0] - b[0]) === 1 && Math.abs(a[1] - b[1]) === 1) { out.splice(i, 1); } } return out; }
  /* no pixel alone in its colour and no two-colour checker.  c: the colour per pixel ('' or null for none); keep: a set of
     pixels that are never changed.  A lone pixel takes the commonest colour beside it (or, with nothing beside it, goes). */
  function tidy(c, W, H, keep) {
    const at = (x, y) => (x < 0 || y < 0 || x >= W || y >= H ? null : c[y * W + x] || null);
    for (let pass = 0; pass < 12; pass++) { let changed = 0;
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, me = c[i]; if (!me || (keep && keep.has(i))) continue;
        const cnt = {}; let any = 0, same = 0;
        for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const v = at(x + dx, y + dy); if (!v) continue; any++; if (v === me) same++; else cnt[v] = (cnt[v] || 0) + (dx && dy ? 1 : 2); }
        if (same) continue; if (!any) { c[i] = null; changed++; continue; }
        let b = null; for (const k in cnt) if (!b || cnt[k] > cnt[b]) b = k; c[i] = b; changed++; }
      for (let y = 0; y + 1 < H; y++) for (let x = 0; x + 1 < W; x++) { const a = at(x, y), b = at(x + 1, y), d = at(x, y + 1), e = at(x + 1, y + 1);
        if (a && b && a === e && b === d && a !== b) { const i = (y + 1) * W + x; if (keep && keep.has(i)) c[y * W + x] = b; else c[i] = a; changed++; } }
      if (!changed) break; }
    return c;
  }
  root.PixelDraw = { S, SUB, camera, project, shade, seen, faces, line, thin, tidy, LIGHT, GAIN, BIAS };
})(typeof globalThis !== 'undefined' ? globalThis : this);
