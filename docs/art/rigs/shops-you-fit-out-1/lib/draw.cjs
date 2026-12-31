'use strict';
/* draw.cjs: a model to two pictures, the day picture and the night light. The shop fittings painter's own rules (same camera, same tint, same
   tone for the way a face looks, one flat tone a face, the tavern kit's clean-up last), with three things it did not need:
     eight headings   o.heading 0..7: 45 degree turns, counter-clockwise from above; 0 shows the front to the camera
     textures         a face's tex(u, v) moves its tone by whole steps (clapboard, shingles in patches, tin): the village kit's own
     paint            a face's paint(e, n, z), in the piece's own metres, names the colour and step itself: floors, papered walls, checked cloth
     glass canvases   a face with cv takes its pixels from a little painted canvas, and the canvas says what each pixel does at night
   Night light is its own picture: only what shines, nothing else, no pool and no glow painted. */
const { despeckle, undot } = require('../../tavern-flat-and-bar-kit/lib/look.cjs');
const S = 32, RAD = Math.PI / 180, SE = Math.sin(40 * RAD), CE = Math.cos(40 * RAD);
const X = (e) => e * S, Y = (n, z) => -(n * SE + z * CE) * S, DEPTH = (n, z) => -n * CE + z * SE;
const TINT = [118, 134, 152], rgb = (h) => typeof h === 'number' ? [h >> 16, (h >> 8) & 255, h & 255] : [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16)), tint = (h) => rgb(h).map((v, i) => Math.round(v * 0.93 + TINT[i] * 0.07));
const R2 = Math.SQRT1_2, COS = [1, R2, 0, -R2, -1, -R2, 0, R2], SIN = [0, R2, 1, R2, 0, -R2, -1, -R2];
const turn = (e, n, h) => [e * COS[h] - n * SIN[h], e * SIN[h] + n * COS[h]];
function toneOf(v) { let x = 0, y = 0, z = 0; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); }
  const l = Math.hypot(x, y, z) || 1; x /= l; y /= l; z /= l; if (-y * CE + z * SE < 0) { x = -x; y = -y; z = -z; } return 2 + 2 * Math.max(0, z) - 0.9 * x * (1 - Math.abs(z)) - 0.2 * Math.max(0, -z); }
/* night colours of a canvas role: 0 the lit room, 1 a dark shape before it, 2 a half-lit shape, 3 the lamp itself, 4 nothing */
const NIGHT = { 0: '#f2b95e', 1: '#7a4524', 2: '#c98440', 3: '#fff0c4', 5: '#d99a4a', 9: '#f8d58c' };
/* models: [{ C, e, n, z, heading }]; o.heading turns the whole. Returns { w, h, px, py, rgba, night }: (px, py) is the ground point */
function draw(ctx, models, o) {
  o = o || {}; const RAMP = ctx.NmcStores.RAMP, H0 = o.heading | 0, polys = []; let bx = [1e9, 1e9, -1e9, -1e9];
  const grow = (x, y) => { bx = [Math.min(bx[0], x), Math.min(bx[1], y), Math.max(bx[2], x), Math.max(bx[3], y)]; }, stamps = [];
  for (const m of models) { const q = (m.heading | 0) & 7, place = (e, n) => { const [a, b] = turn(e, n, q); return turn(a + (m.e || 0), b + (m.n || 0), H0); };
    for (const f of m.C.out) { const w = f.v.map((p) => { const [a, b] = place(-p[0], -p[1]); return [a, b, p[2] + (m.z || 0)]; }), s = w.map((p) => [X(p[0]), Y(p[1], p[2]), DEPTH(p[1], p[2])]); s.forEach((p) => grow(p[0], p[1]));
      polys.push({ f, s, o: f.paint && f.v.map((p) => [-p[0], -p[1], p[2]]), step: f.tone != null ? f.tone : Math.round(toneOf(w) + (f.b || 0)) }); }
    for (const t of m.C.stamps || []) { const [a, b] = place(t.e, t.n), x = Math.round(X(a) - t.w / 2), y = Math.round(Y(b, t.z + (m.z || 0))); grow(x, y - t.h); grow(x + t.w, y); stamps.push({ t, x, y, d: DEPTH(b, t.z + (m.z || 0)) }); } }
  bx = o.box ? o.box.slice() : [Math.floor(bx[0] + 0.01) - 1, Math.floor(bx[1] + 0.01) - 1, Math.ceil(bx[2] - 0.01) + 1, Math.ceil(bx[3] - 0.01) + 1];
  const W = bx[2] - bx[0], H = bx[3] - bx[1], N = W * H, rgba = new Uint8Array(N * 4), night = new Uint8Array(N * 4), zb = new Float64Array(N).fill(-1e9), keep = new Uint8Array(N), memo = new Map();
  const colour = (mat, i) => { const k = mat + i; let c = memo.get(k); if (!c) { const r = RAMP[mat]; if (!r) throw new Error('no ramp ' + mat); c = tint(r[Math.max(0, Math.min(r.length - 1, i))]); memo.set(k, c); } return c; };
  const put = (i, d, c, lit, held) => { zb[i] = d; keep[i] = held ? 1 : 0; rgba.set([c[0], c[1], c[2], 255], i * 4); if (lit) night.set([lit[0], lit[1], lit[2], 255], i * 4); else night.fill(0, i * 4, i * 4 + 4); };
  for (const p of polys) { const s = p.s, f = p.f; for (let k = 1; k < s.length - 1; k++) { const A = s[0], B = s[k], D = s[k + 1], det = (B[0] - A[0]) * (D[1] - A[1]) - (D[0] - A[0]) * (B[1] - A[1]); if (Math.abs(det) < 1e-7) continue;
    if (f.oneSided && det > 0) continue; const x0 = Math.max(bx[0], Math.floor(Math.min(A[0], B[0], D[0]))), x1 = Math.min(bx[2] - 1, Math.ceil(Math.max(A[0], B[0], D[0]))), y0 = Math.max(bx[1], Math.floor(Math.min(A[1], B[1], D[1]))), y1 = Math.min(bx[3] - 1, Math.ceil(Math.max(A[1], B[1], D[1])));
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const qx = x + 0.5 - A[0], qy = y + 0.5 - A[1], u = (qx * (D[1] - A[1]) - (D[0] - A[0]) * qy) / det, v = ((B[0] - A[0]) * qy - qx * (B[1] - A[1])) / det; if (u < -1e-9 || v < -1e-9 || u + v > 1 + 1e-9) continue;
      const d = A[2] + u * (B[2] - A[2]) + v * (D[2] - A[2]) + (f.lift || 0), i = (y - bx[1]) * W + x - bx[0]; if (d <= zb[i] + 1e-6) continue; const at = f.uv && [0, 1].map((j) => f.uv[0][j] + u * (f.uv[k][j] - f.uv[0][j]) + v * (f.uv[k + 1][j] - f.uv[0][j]));
      if (f.cv) { const c = f.cv, cx = Math.max(0, Math.min(c.w - 1, Math.floor(at[0]))), cy = Math.max(0, Math.min(c.h - 1, c.h - 1 - Math.floor(at[1]))), j = cy * c.w + cx; if (c.col[j] < 0) continue; const nn = c.flat ? null : NIGHT[c.role[j]]; put(i, d, tint(c.col[j]), nn && rgb(nn), true); continue; }
      if (p.o) { const a = p.o[0], b = p.o[k], c = p.o[k + 1], r = f.paint(...[0, 1, 2].map((j) => a[j] + u * (b[j] - a[j]) + v * (c[j] - a[j]))); if (r) put(i, d, colour(r[0], r[1]), null, false); continue; }
      put(i, d, colour(f.mat, p.step + (f.tex && at ? f.tex(at[0], at[1]) : 0)), f.em ? rgb(NIGHT[f.em] || NIGHT[3]) : null, f.held); } } }
  for (const { t, x, y, d } of stamps) for (let r = 0; r < t.h; r++) for (let c = 0; c < t.w; c++) { const q = t.px[r * t.w + c]; if (!q) continue; const a = x + c - bx[0], b = y - t.h + r - bx[1]; if (a < 0 || b < 0 || a >= W || b >= H) continue; const dd = d + (t.h - r - 0.5) / S / CE * SE + 0.012, i = b * W + a; if (dd > zb[i]) put(i, dd, colour(q[0], q[1]), null, false); }
  const im = { w: W, h: H, px: -bx[0], py: -bx[1], rgba, night }; if (o.clean !== false) for (let k = 0; k < 6; k++) if (!(despeckle(im, keep) + undot(im, keep))) break; return im; }
function trim(im) { let a = im.w, b = -1, c = im.h, d = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { a = Math.min(a, x); b = Math.max(b, x); c = Math.min(c, y); d = Math.max(d, y); } return b < 0 ? im : recut(im, a - 1, c - 1, b - a + 3, d - c + 3); }
function recut(im, x0, y0, w, h) { const o = { w, h, px: im.px - x0, py: im.py - y0, rgba: new Uint8Array(w * h * 4), night: new Uint8Array(w * h * 4) }; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X1 = x + x0, Y1 = y + y0; if (X1 < 0 || Y1 < 0 || X1 >= im.w || Y1 >= im.h) continue; const s = (Y1 * im.w + X1) * 4, t = (y * w + x) * 4; for (let k = 0; k < 4; k++) { o.rgba[t + k] = im.rgba[s + k]; if (im.night) o.night[t + k] = im.night[s + k]; } } return o; }
/* pictures brought to one size with one ground point */
function sameCell(ims) { const L = Math.max(...ims.map((i) => i.px)), T = Math.max(...ims.map((i) => i.py)), R = Math.max(...ims.map((i) => i.w - i.px)), B = Math.max(...ims.map((i) => i.h - i.py)); return ims.map((i) => recut(i, i.px - L, i.py - T, L + R, T + B)); }
module.exports = { S, SE, CE, X, Y, turn, draw, trim, recut, sameCell, NIGHT, rgb, tint };
