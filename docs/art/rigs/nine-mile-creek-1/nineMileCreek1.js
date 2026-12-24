/* NINE MILE CREEK, PASS 1 (globalThis.NineMileCreek1): the shopfronts, the street and the square, the wharf's gear and the standing winter
   pieces. This file is the loader's root: the shared tools. The parts (parts/part1..4) add their kinds to it.
   Load after the plaza kit's list (docs/art/rigs/nmc-main-street-plaza-kit/lib/host.cjs), see lib/host.cjs here. No kit file is edited.

   Built the way the town already is: plan metres (e east, n north, z up), 32 px to the metre, the 40 degree camera, dir 4 faces the camera.
   Three ways to draw, all whole pixels, solid or clear:
     model   faces on NmcStores' builder, lit by the kits' own light pass (buildings, furniture, gear);
     canvas  a small pixel painter for what stands behind a pane of glass: colours by day, and a role for the night picture;
     field   a height field walked pixel by pixel, for snow, tarps, stains and puddles. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('nineMileCreek1.js: load the plaza kit first');
  const S = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180), ZP = S * CE, NP = S * SE, fl = Math.floor, hsh = NS.lib.hsh, md = NS.lib.md;
  const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];

  // ---- the kit's own colours: close steps for roofs (the quietest part of a picture), and what the street and winter need ----------------
  Object.assign(NS.RAMP, {
    nmRoofSlate: ['#30363c', '#3a4147', '#444c52', '#4d555b', '#565e64', '#60686d'], nmRoofBrown: ['#3b332c', '#463d35', '#51473e', '#5b5047', '#655a50', '#70645a'],
    nmRoofCedar: ['#474237', '#534d41', '#5f584b', '#696255', '#736c5e', '#7e7768'], nmRoofPlum: ['#343037', '#3e3a42', '#48444c', '#514d55', '#5a565e', '#645f67'],
    nmRoofMoss: ['#333a34', '#3d453d', '#475047', '#505950', '#596259', '#636c62'], nmRoofGreen: ['#1f4632', '#28543c', '#316146', '#3a6d50', '#437859', '#4d8463'],
    nmRoofRed: ['#4c2822', '#5a312a', '#683a32', '#744339', '#7f4c41', '#8b564a'], nmGravel: ['#4a4a45', '#55554f', '#605f59', '#6a6962', '#74736b', '#7f7d75'],
    nmTar: ['#33353a', '#3c3e43', '#45474c', '#4d4f54', '#56585c', '#5f6165'], nmSnow: ['#8ba0b4', '#a5b7c8', '#bfcdd9', '#d5dfe6', '#e7edef', '#f5f7f5'],
    nmSlush: ['#4c5259', '#5d646b', '#70777e', '#848b91', '#9aa1a6', '#b1b7ba'], nmFir: ['#14302a', '#1c3f31', '#26503a', '#326144', '#42734f', '#56865d'],
    nmHoly: ['#57121a', '#7a1a22', '#9c262b', '#bb3a37', '#d15549', '#e2766a'], nmBulb: ['#a56a2a', '#bf8436', '#d69f4a', '#e8b964', '#f5d288', '#ffe8b4'],
    nmOil: ['#5c4712', '#7c6119', '#9f7d22', '#c09a2f', '#d9b547', '#ebcd6c'], nmCanvas: ['#4d4a3c', '#615d4b', '#76715b', '#8b856c', '#9f997e', '#b3ad92'],
    nmTarpB: ['#17304a', '#1f3f5f', '#294f74', '#356089', '#45739c', '#5a87ae'], nmTarpG: ['#1f3429', '#294434', '#345440', '#40654d', '#50775b', '#63896c'],
    nmPuddle: ['#3d474b', '#465156', '#505c61', '#59666b', '#637076', '#6d7b81'],
    nmPaper: ['#8a7f64', '#a4987a', '#bcb091', '#d1c6a8', '#e2d9be', '#f0e9d3'], nmConc: ['#5d5c57', '#6b6a64', '#797871', '#86857d', '#93928a', '#a19f97'],
  });

  Object.assign(NS.RAMP, { nmWireG: ['#1c3326', '#274433', '#335641', '#40694f', '#4f7c5f', '#618f71'], nmWireY: ['#5b4a16', '#78621f', '#957b2a', '#b0943a', '#c6ab50', '#d7c06c'], nmWireB: ['#1b3247', '#27445e', '#345775', '#446b8c', '#5780a1', '#6f96b5'], nmTwine: ['#7a3d1e', '#985029', '#b36636', '#c87e49', '#d99862', '#e6b283'], nmTote: ['#22405a', '#2d5272', '#39648a', '#48789f', '#5b8cb2', '#739fc2'], nmBox: ['#5c4a33', '#73603f', '#8a754f', '#a08b63', '#b5a179', '#c7b591'] });

  // ---- the painter: a canvas behind glass. Roles for the night picture: 0 lit ground, 1 dark shape, 2 half-lit shape, 3 a lamp ------------
  function canvas(w, h) { const n = w * h, c = { w, h, col: new Int32Array(n).fill(-1), role: new Uint8Array(n) };
    const h2n = (s) => typeof s === 'number' ? s : parseInt(s.slice(1), 16);
    c.px = (x, y, col, role) => { x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= w || y >= h) return; const i = y * w + x; c.col[i] = h2n(col); c.role[i] = role == null ? 1 : role; };
    c.rect = (x, y, rw, rh, col, role) => { for (let j = 0; j < rh; j++) for (let i = 0; i < rw; i++) c.px(Math.round(x) + i, Math.round(y) + j, col, role); return c; };
    c.oval = (cx, cy, rx, ry, col, role) => { for (let y = Math.ceil(cy - ry); y <= cy + ry; y++) for (let x = Math.ceil(cx - rx); x <= cx + rx; x++) { const dx = (x - cx) / (rx + 0.2), dy = (y - cy) / (ry + 0.2); if (dx * dx + dy * dy <= 1) c.px(x, y, col, role); } return c; };
    c.line = (x0, y0, x1, y1, t, col, role) => { const L = Math.max(1, Math.ceil(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0)))); for (let i = 0; i <= L; i++) c.rect(x0 + (x1 - x0) * i / L - (t - 1) / 2, y0 + (y1 - y0) * i / L - (t - 1) / 2, t, t, col, role); return c; };
    c.poly = (P, col, role) => { const ys = P.map(p => p[1]); for (let y = Math.ceil(Math.min(...ys)); y <= Math.max(...ys); y++) { const xs = []; for (let i = 0; i < P.length; i++) { const a = P[i], b = P[(i + 1) % P.length]; if ((a[1] <= y && b[1] > y) || (b[1] <= y && a[1] > y)) xs.push(a[0] + (y - a[1]) / (b[1] - a[1]) * (b[0] - a[0])); } xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.ceil(xs[k] - 0.5); x <= xs[k + 1] - 0.5 + 1e-6; x++) c.px(x, y, col, role); } return c; };
    /* a hand-drawn picture: rows of characters, key: character -> [colour, role]; its foot at (x, y), x its middle */
    c.art = (rows, key, x, y) => { const W0 = Math.max(...rows.map(r => r.length)), X = Math.round(x - W0 / 2), Y = Math.round(y) - rows.length + 1; rows.forEach((r, j) => { for (let i = 0; i < r.length; i++) { const k = key[r[i]]; if (k) c.px(X + i, Y + j, k[0], k[1]); } }); return c; };
    return c; }

  // ---- a field: each pixel of a picture answered by a function of the ground --------------------------------------------------------------
  /* a flat mark on the ground: f(x, y) in metres from its middle -> a ramp step colour (hex) or null */
  function flatField(w, d, f) { const W = Math.ceil(w * S) + 2, H = Math.ceil(d * NP) + 2, im = blank(W, H, W >> 1, H >> 1);
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const c = f((x + 0.5 - im.px) / S, -(y + 0.5 - im.py) / NP); if (c) set(im, x, y, c); } return tidy(im); }
  /* a mound: h(x, y) its height in metres (0 or less: nothing), ramp six colours; lit from the upper left in flat steps. o.mat(x, y, z, step) may recolour */
  function moundField(w, d, top, h, ramp, o) { o = o || {}; const W = Math.ceil(w * S) + 4, up = Math.ceil(top * ZP), H = Math.ceil(d * NP) + up + 4, im = blank(W, H, W >> 1, up + 2 + Math.ceil(d * NP / 2)), R = ramp.map(hex);
    const dn = 1 / NP / 2, L = [-0.45, -0.38, 0.81];
    for (let x = 0; x < W; x++) { const X = (x + 0.5 - im.px) / S; if (o.clipX && Math.abs(X) > o.clipX) continue; let seen = H; for (let y0 = -d / 2; y0 <= d / 2; y0 += dn) { const z = h(X, y0); if (!(z > 0.015)) continue; const sy = im.py - y0 * NP - z * ZP, t = Math.max(0, Math.floor(sy)); if (t >= seen) continue;
      const e = 0.09, gx = (h(X + e, y0) - h(X - e, y0)) / (2 * e), gy = (h(X, y0 + e) - h(X, y0 - e)) / (2 * e), m = Math.hypot(gx, gy, 1), l = (-gx * L[0] - gy * L[1] + L[2]) / m;
      let k = l > 0.97 ? 5 : l > 0.83 ? 4 : l > 0.6 ? 3 : l > 0.3 ? 2 : 1; if (o.lift) k = Math.max(0, Math.min(5, k + o.lift)); const base = Math.floor(im.py - y0 * NP);
      for (let y = t; y < Math.min(seen, Math.max(t + 1, base + 1)); y++) { const zz = (im.py - y0 * NP - y) / ZP, c = o.mat ? o.mat(X, y0, zz, k) : null; set(im, x, y, c || R[k]); } seen = t; } }
    return tidy(im); }
  function blank(w, h, px, py) { return { w, h, px, py, rgba: new Uint8ClampedArray(w * h * 4) }; }
  function set(im, x, y, c) { if (x < 0 || y < 0 || x >= im.w || y >= im.h) return; if (typeof c === 'string') c = hex(c); const i = (y * im.w + x) * 4; im.rgba[i] = c[0]; im.rgba[i + 1] = c[1]; im.rgba[i + 2] = c[2]; im.rgba[i + 3] = 255; }
  /* no speck: a run of one colour smaller than `least` takes the colour most of its rim has (or goes clear) */
  function tidy(im, least, keep, preserveMask) { least = least || 4; const { w, h, rgba } = im, N = w * h, col = new Int32Array(N); for (let i = 0; i < N; i++) col[i] = rgba[i * 4 + 3] ? (rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]) : -1;
    for (let pass = 0; pass < 6; pass++) { const seen = new Uint8Array(N); let did = 0;
      for (let s = 0; s < N; s++) { if (seen[s] || col[s] < 0 || (keep && keep[s])) continue; const c = col[s], q = [s]; seen[s] = 1; const rim = new Map(); for (let k = 0; k < q.length; k++) { const i = q[k], x = i % w, y = (i - x) / w; for (const j of [x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1, y > 0 ? i - w : -1, y < h - 1 ? i + w : -1]) { if (j < 0) continue; if (col[j] === c && !(keep && keep[j])) { if (!seen[j]) { seen[j] = 1; q.push(j); } } else rim.set(col[j], (rim.get(col[j]) || 0) + 1); } }
        if (q.length >= least) continue; let best = -2, bn = 0; for (const [k, n] of rim) { if (preserveMask && k < 0) continue; const v = k < 0 ? n * 0.6 : n; if (v > bn) { bn = v; best = k; } } if (best === -2 && preserveMask) continue; if (best === -2) best = -1; for (const i of q) col[i] = best; did++; }
      if (!did) break; }
    for (let i = 0; i < N; i++) { const a = i * 4, c = col[i]; if (c < 0) rgba[a] = rgba[a + 1] = rgba[a + 2] = rgba[a + 3] = 0; else { rgba[a] = c >> 16; rgba[a + 1] = (c >> 8) & 255; rgba[a + 2] = c & 255; rgba[a + 3] = 255; } } return im; }
  /* smooth value noise, seeded, 0..1 */
  function noise(x, y, s) { const i = fl(x), j = fl(y), u = x - i, v = y - j, a = u * u * (3 - 2 * u), b = v * v * (3 - 2 * v), g = (p, q) => hsh(p, q, s); return (g(i, j) * (1 - a) + g(i + 1, j) * a) * (1 - b) + (g(i, j + 1) * (1 - a) + g(i + 1, j + 1) * a) * b; }

  root.NineMileCreek1 = { revision: '1.0', S, SE, CE, ZP, NP, hex, canvas, flatField, moundField, blank, set, tidy, noise, hsh, md, KINDS: {}, PIECES: {} };
})(typeof globalThis !== 'undefined' ? globalThis : this);
