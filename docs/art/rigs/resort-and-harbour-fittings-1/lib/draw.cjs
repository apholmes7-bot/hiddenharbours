'use strict';
/* A COPY of shop-fittings-1/lib/draw.cjs, commit 2b7f8362 of art/rooms-2-nine-mile-creek, unchanged but for this line and calm() (NEW).
   draw.cjs: a model to a picture. The camera is the street buildings' own (NmcStores.render at dir 4: 40 degrees, 32 px a metre):
   screen x = e * 32, screen y = -(n * sin 40 + z * cos 40) * 32. One z-buffer, one flat tone a face, no light pass: the tone of a
   face is its ramp step, measured from the tavern kit's day pictures (a top four steps up, a south front two; review/calibration).
   Stamps are little pictures of whole pixels that stand upright on a point and always face the camera, so the goods on a shelf read
   whichever way the shelf is turned. Then the tavern kit's own clean-up (lone pixels and dots). */
const { despeckle, undot } = require('../../tavern-flat-and-bar-kit/lib/look.cjs');
const S = 32, RAD = Math.PI / 180, SE = Math.sin(40 * RAD), CE = Math.cos(40 * RAD);
const X = (e) => e * S, Y = (n, z) => -(n * SE + z * CE) * S, DEPTH = (n, z) => -n * CE + z * SE;
/* the tavern pictures' day tint: every tone a little toward the cool sky (the shared light pass does this to the same ramps) */
const tint = (h) => { const t = [118, 134, 152], k = 0.07; return [0, 1, 2].map((i) => Math.round(parseInt(h.slice(1 + i * 2, 3 + i * 2), 16) * (1 - k) + t[i] * k)); };
const TURN = { S: 0, E: 1, N: 2, W: 3 };   // quarter turns, counter-clockwise seen from above, that take a show face from south to that side
const turn = (e, n, q) => q === 0 ? [e, n] : q === 1 ? [-n, e] : q === 2 ? [-e, -n] : [n, -e];
function toneOf(f) {   // a face's ramp step from the way it faces: [e, n, z] normal toward the camera
  const v = f.w; let x = 0, y = 0, z = 0;
  for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); }
  const l = Math.hypot(x, y, z) || 1; x /= l; y /= l; z /= l; if (-y * CE + z * SE < 0) { x = -x; y = -y; z = -z; }
  return 2 + 2 * Math.max(0, z) - 0.9 * x * (1 - Math.abs(z)) - 0.2 * Math.max(0, -z);
}
/* models: [{ C, e, n, z, face }], each C a builder's bag (out: faces in the stores kit's frame, stamps, lamps). Returns a picture whose
   (px, py) is the ground point (0, 0, 0). o.box fixes the frame [x0, y0, x1, y1]; o.clean false skips the clean-up. */
function draw(ctx, models, o) {
  o = o || {}; const RAMP = ctx.NmcStores.RAMP, polys = [], stamps = []; let bx = [1e9, 1e9, -1e9, -1e9];
  const grow = (x, y) => { if (x < bx[0]) bx[0] = x; if (y < bx[1]) bx[1] = y; if (x > bx[2]) bx[2] = x; if (y > bx[3]) bx[3] = y; };
  for (const m of models) { const q = TURN[m.face || 'S'], e0 = m.e || 0, n0 = m.n || 0, z0 = m.z || 0;
    for (const f of m.C.out) { const w = f.v.map((p) => { const [a, b] = turn(-p[0], -p[1], q); return [a + e0, b + n0, p[2] + z0]; });
      const s = w.map((p) => [X(p[0]), Y(p[1], p[2]), DEPTH(p[1], p[2])]); s.forEach((p) => grow(p[0], p[1])); polys.push({ f, w, s, step: f.tone != null ? f.tone : Math.round(toneOf({ w }) + (f.b || 0)) }); }
    for (const t of m.C.stamps || []) { const [a, b] = turn(t.e, t.n, q), p = [a + e0, b + n0, t.z + z0], x = Math.round(X(p[0]) - t.w / 2), y = Math.round(Y(p[1], p[2]));
      grow(x, y - t.h); grow(x + t.w, y); stamps.push({ t, x, y, d: DEPTH(p[1], p[2]) }); } }
  if (o.box) bx = o.box.slice(); else bx = [Math.floor(bx[0] + 0.01) - 1, Math.floor(bx[1] + 0.01) - 1, Math.ceil(bx[2] - 0.01) + 1, Math.ceil(bx[3] - 0.01) + 1];
  const W = bx[2] - bx[0], H = bx[3] - bx[1], rgba = new Uint8Array(W * H * 4), zb = new Float64Array(W * H).fill(-1e9), who = new Int32Array(W * H).fill(-1), cache = new Map();
  const colour = (mat, i) => { const k = mat + i; let c = cache.get(k); if (!c) { const r = RAMP[mat]; if (!r) throw new Error('no ramp ' + mat); c = tint(r[Math.max(0, Math.min(r.length - 1, i))]); cache.set(k, c); } return c; };
  const put = (i, d, c, id) => { zb[i] = d; who[i] = id; rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255; };
  polys.forEach((p, id) => { const s = p.s; for (let k = 1; k < s.length - 1; k++) { const A = s[0], B = s[k], D = s[k + 1], det = (B[0] - A[0]) * (D[1] - A[1]) - (D[0] - A[0]) * (B[1] - A[1]); if (Math.abs(det) < 1e-7) continue;
    const x0 = Math.max(bx[0], Math.floor(Math.min(A[0], B[0], D[0]))), x1 = Math.min(bx[2] - 1, Math.ceil(Math.max(A[0], B[0], D[0]))), y0 = Math.max(bx[1], Math.floor(Math.min(A[1], B[1], D[1]))), y1 = Math.min(bx[3] - 1, Math.ceil(Math.max(A[1], B[1], D[1])));
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const px = x + 0.5 - A[0], py = y + 0.5 - A[1], u = (px * (D[1] - A[1]) - (D[0] - A[0]) * py) / det, v = ((B[0] - A[0]) * py - px * (B[1] - A[1])) / det;
      if (u < -1e-9 || v < -1e-9 || u + v > 1 + 1e-9) continue; const d = A[2] + u * (B[2] - A[2]) + v * (D[2] - A[2]) + (p.f.lift || 0), i = (y - bx[1]) * W + x - bx[0]; if (d <= zb[i] + 1e-6) continue;
      let mat = p.f.mat, st = p.step; if (p.f.paint) { const a = p.w[0], b = p.w[k], c = p.w[k + 1], at = [0, 1, 2].map((j) => a[j] + u * (b[j] - a[j]) + v * (c[j] - a[j])), r = p.f.paint(at[0], at[1], at[2], x, y); if (!r) continue; mat = r[0]; st = r[1]; }
      put(i, d, colour(mat, st), id); } } });
  for (const { t, x, y, d } of stamps) for (let r = 0; r < t.h; r++) for (let c = 0; c < t.w; c++) { const q = t.px[r * t.w + c]; if (!q) continue; const X0 = x + c - bx[0], Y0 = y - t.h + r - bx[1]; if (X0 < 0 || Y0 < 0 || X0 >= W || Y0 >= H) continue;
    const dd = d + (t.h - r - 0.5) / S / CE * SE + 0.012, i = Y0 * W + X0; if (dd <= zb[i]) continue; put(i, dd, colour(q[0], q[1]), polys.length); }
  const im = { w: W, h: H, px: -bx[0], py: -bx[1], rgba, who, zb };
  if (o.clean !== false) for (let k = 0; k < 4; k++) if (!(despeckle(im) + undot(im))) break;
  return o.clean !== false ? calm(im) : im;
}
/* NEW (as home-furniture-1/lib/draw.cjs does): while more than 4 % of a picture's pixels are unlike all four neighbours, each of them takes the tone most of its neighbours share */
function calm(im) { const { w: W, h: H, rgba: p } = im, eq = (i, j) => p[j * 4 + 3] && p[i * 4] === p[j * 4] && p[i * 4 + 1] === p[j * 4 + 1] && p[i * 4 + 2] === p[j * 4 + 2]; for (let k = 0; k < 6; k++) { let all = 0; const L = []; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!p[i * 4 + 3]) continue; all++; if (!((x && eq(i, i - 1)) || (x < W - 1 && eq(i, i + 1)) || (y && eq(i, i - W)) || (y < H - 1 && eq(i, i + W)))) L.push(i); } if (L.length <= all * 0.04) break; for (const i of L) { const v = new Map(); for (const j of [i - 1, i + 1, i - W, i + W]) { if (j < 0 || j >= W * H || !p[j * 4 + 3]) continue; const c = p[j * 4] << 16 | p[j * 4 + 1] << 8 | p[j * 4 + 2]; v.set(c, (v.get(c) || 0) + 1); } let b = -1, n = 0; for (const [c, q] of v) if (q > n || (q === n && c < b)) { b = c; n = q; } if (b >= 0) { p[i * 4] = b >> 16; p[i * 4 + 1] = b >> 8 & 255; p[i * 4 + 2] = b & 255; } else p[i * 4 + 3] = 0; } } return im; }
/* cut a picture to its own ink, one clear pixel round it */
function trim(im) { let a = im.w, b = -1, c = im.h, d = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { if (x < a) a = x; if (x > b) b = x; if (y < c) c = y; if (y > d) d = y; }
  if (b < 0) return im; a--; c--; b++; d++; const w = b - a + 1, h = d - c + 1, o = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X1 = x + a, Y1 = y + c; if (X1 < 0 || Y1 < 0 || X1 >= im.w || Y1 >= im.h) continue; const s = (Y1 * im.w + X1) * 4, t = (y * w + x) * 4; for (let k = 0; k < 4; k++) o[t + k] = im.rgba[s + k]; }
  return { w, h, px: im.px - a, py: im.py - c, rgba: o }; }
/* sheets */
const sheet = (w, h, c) => { const o = new Uint8Array(w * h * 4); for (let i = 0; i < w * h; i++) { o[i * 4] = c[0]; o[i * 4 + 1] = c[1]; o[i * 4 + 2] = c[2]; o[i * 4 + 3] = 255; } return { w, h, rgba: o }; };
function blit(dst, im, x, y, k, f) { k = k || 1; for (let r = 0; r < im.h * k; r++) for (let c = 0; c < im.w * k; c++) { const s = ((r / k | 0) * im.w + (c / k | 0)) * 4; if (!im.rgba[s + 3]) continue; const X1 = x + c, Y1 = y + r; if (X1 < 0 || Y1 < 0 || X1 >= dst.w || Y1 >= dst.h) continue;
  const t = (Y1 * dst.w + X1) * 4; for (let j = 0; j < 3; j++) dst.rgba[t + j] = f ? f(im.rgba[s + j], j) : im.rgba[s + j]; dst.rgba[t + 3] = 255; } }
module.exports = { S, SE, CE, X, Y, DEPTH, TURN, turn, draw, trim, sheet, blit };
