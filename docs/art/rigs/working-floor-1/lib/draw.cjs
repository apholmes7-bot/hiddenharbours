'use strict';
/* draw.cjs: a model to a picture, at any of eight headings.
   The camera, the tone of a face and the colour ramps are the shop fittings kit's (shop-fittings-1/lib/draw.cjs, loaded for its ramps, never
   edited): 32 px a metre, 40 degrees, one flat tone a face, a top two steps up, west lit, east dark. That kit turns by quarters; this one
   also by 45 degrees, because a floor may lie at any of eight headings and its squares turn with it.

   A model lives in its own metres: e right, n away, z up, origin on the floor in the middle of its footprint, show face south (-n).
   A heading is the way the show face looks: 0 N, 1 NE, 2 E, 3 SE, 4 S, 5 SW, 6 W, 7 NW (the people's own order).
   Everything is drawn into one fixed cell per piece, so all headings and states share one pivot. */
const RAMP = require('./ramps.cjs');
const S = 32, RAD = Math.PI / 180, SE = Math.sin(40 * RAD), CE = Math.cos(40 * RAD);
const DIRS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], EPS = 1e-4;
/* the turn: cos and sin are exact at the quarters, so a straight piece never slips by a pixel */
const Q = Math.SQRT1_2, COS8 = [1, Q, 0, -Q, -1, -Q, 0, Q], SIN8 = [0, Q, 1, Q, 0, -Q, -1, -Q];
const turn = (e, n, h) => { const k = (12 - h) % 8, c = COS8[k], s = SIN8[k]; return [e * c - n * s, e * s + n * c]; };
/* a point of the piece, in screen pixels from its pivot (y down) */
const project = (p, h) => { const [e, n] = turn(p[0], p[1], h); return [e * S, -(n * SE + p[2] * CE) * S]; };
const depth = (n, z) => -n * CE + z * SE;

// ---- the builder's bag ------------------------------------------------------------------------------------------------------------------
const bag = () => ({ faces: [], stamps: [] });
/* a flat face. o.b shifts its tone, o.paint(e, n, z, x, y) (x, y: pixels from the pivot) may give a pixel its own [ramp, step], a step shift (number), or null for a hole */
function face(C, v, mat, o) { C.faces.push(Object.assign({ v, mat, b: 0 }, o)); }
function box(C, e0, e1, n0, n1, z0, z1, mat, o) { o = o || {}; const p = (a, b, c) => [a, b, c], f = (v, k) => { if (o.skip && o.skip.includes(k)) return; face(C, v, (o.mats && o.mats[k]) || mat, { b: (o.b || 0) + ((o.bs && o.bs[k]) || 0), paint: o.paint && o.paint[k] }); };
  f([p(e0, n0, z1), p(e1, n0, z1), p(e1, n1, z1), p(e0, n1, z1)], 'top'); f([p(e0, n0, z0), p(e1, n0, z0), p(e1, n0, z1), p(e0, n0, z1)], 's'); f([p(e1, n1, z0), p(e0, n1, z0), p(e0, n1, z1), p(e1, n1, z1)], 'n');
  f([p(e0, n1, z0), p(e0, n0, z0), p(e0, n0, z1), p(e0, n1, z1)], 'w'); f([p(e1, n0, z0), p(e1, n1, z0), p(e1, n1, z1), p(e1, n0, z1)], 'e'); }
/* a square bar from a to b, t thick */
function bar(C, a, b, t, mat, o) { const d = [0, 1, 2].map((i) => b[i] - a[i]), l = Math.hypot(...d), u = d.map((x) => x / l), up = Math.abs(u[2]) < 0.9 ? [0, 0, 1] : [1, 0, 0];
  const cr = (p, q) => [p[1] * q[2] - p[2] * q[1], p[2] * q[0] - p[0] * q[2], p[0] * q[1] - p[1] * q[0]], nm = (p) => { const k = Math.hypot(...p); return p.map((x) => x / k); }, x = nm(cr(u, up)), y = cr(x, u), h = t / 2;
  const at = (p, i, j) => [0, 1, 2].map((k) => p[k] + x[k] * i * h + y[k] * j * h), ring = [[-1, -1], [1, -1], [1, 1], [-1, 1]];
  for (let i = 0; i < 4; i++) { const p = ring[i], q = ring[(i + 1) % 4]; face(C, [at(a, ...p), at(b, ...p), at(b, ...q), at(a, ...q)], mat, o); } face(C, ring.map((r) => at(a, ...r)), mat, o); face(C, ring.map((r) => at(b, ...r)), mat, o); }
/* an upright drum of k sides */
function drum(C, e, n, r, z0, z1, k, mat, o) { o = o || {}; const P = (i, z) => { const a = (i + 0.5) / k * 2 * Math.PI; return [e + Math.cos(a) * r, n + Math.sin(a) * r, z]; }, top = []; for (let i = 0; i < k; i++) { face(C, [P(i, z0), P(i + 1, z0), P(i + 1, z1), P(i, z1)], mat, o); top.push(P(i, z1)); } if (o.open !== true) face(C, top, o.top || mat, o); }
/* a stamp may also be a finished picture, pic(heading), laid flat with its middle on the point: the game's own fish */
/* a stamp: whole pixels that stand on a point and always face the camera, as the shop fittings' goods do. rows: digits are steps of `mat` */
function stamp(C, e, n, z, rows, mat) { C.stamps.push({ e, n, z, rows, mat }); }

function toneOf(w) { let x = 0, y = 0, z = 0; for (let i = 0; i < w.length; i++) { const a = w[i], b = w[(i + 1) % w.length]; x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); }
  const l = Math.hypot(x, y, z) || 1; x /= l; y /= l; z /= l; if (-y * CE + z * SE < 0) { x = -x; y = -y; z = -z; } return 2 + 2 * Math.max(0, z) - 0.9 * x * (1 - Math.abs(z)) - 0.2 * Math.max(0, -z); }

/* one picture. cell: { w, h, px, py }. Throws if the piece does not fit with a clear pixel round it */
function render(C, h, cell, o) { o = o || {}; const W = cell.w, H = cell.h, zb = new Float64Array(W * H).fill(-1e9), ink = new Array(W * H).fill(0);
  const colour = (m, s) => { const r = RAMP[m]; if (!r) throw new Error('no ramp ' + m); return r[Math.max(0, Math.min(r.length - 1, s))]; };
  const put = (x, y, d, c) => { if (x < 1 || y < 1 || x >= W - 1 || y >= H - 1) if (o.clip) return; else throw new Error(`outside its cell at ${x},${y} of ${W}x${H}`); const i = y * W + x; if (d <= zb[i] + 1e-6) return false; zb[i] = d; ink[i] = c; return true; };
  let fi = -1; for (const f of C.faces) { fi++; const w = f.v.map((p) => [...turn(p[0], p[1], h), p[2]]), s = w.map((p) => [cell.px + p[0] * S, cell.py - (p[1] * SE + p[2] * CE) * S, depth(p[1], p[2])]), st = Math.round(toneOf(w) + f.b);
    for (let k = 1; k < s.length - 1; k++) { const A = s[0], B = s[k], D = s[k + 1], det = (B[0] - A[0]) * (D[1] - A[1]) - (D[0] - A[0]) * (B[1] - A[1]); if (Math.abs(det) < 1e-7) continue;
      const x0 = Math.floor(Math.min(A[0], B[0], D[0])), x1 = Math.ceil(Math.max(A[0], B[0], D[0])), y0 = Math.floor(Math.min(A[1], B[1], D[1])), y1 = Math.ceil(Math.max(A[1], B[1], D[1]));
      for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const X = x + 0.5 + EPS - A[0], Y = y + 0.5 + EPS - A[1], u = (X * (D[1] - A[1]) - (D[0] - A[0]) * Y) / det, v = ((B[0] - A[0]) * Y - X * (B[1] - A[1])) / det; if (u < -1e-9 || v < -1e-9 || u + v > 1 + 1e-9) continue;
        let m = f.mat, t = st; if (f.paint) { const a = f.v[0], b = f.v[k], c = f.v[k + 1], r = f.paint(...[0, 1, 2].map((j) => a[j] + u * (b[j] - a[j]) + v * (c[j] - a[j])), x - cell.px, y - cell.py); if (r === null) continue; if (typeof r === 'number') t += r; else if (r) { m = r[0]; t = r[1]; } }
        /* o.seen: which face each pixel shows, and where on the model */
        if (put(x, y, A[2] + u * (B[2] - A[2]) + v * (D[2] - A[2]), colour(m, t)) && o.seen) { const i = y * W + x, a = f.v[0], b = f.v[k], c = f.v[k + 1]; o.seen.f[i] = fi; for (let j = 0; j < 3; j++) o.seen.p[i * 3 + j] = a[j] + u * (b[j] - a[j]) + v * (c[j] - a[j]); } } } }
  for (const q of C.stamps) if (q.pic) { const [e, n] = turn(q.e, q.n, h), p = q.pic(h), x = Math.round(cell.px + e * S - p.w / 2), y = Math.round(cell.py - (n * SE + q.z * CE) * S - p.h / 2), d = depth(n, q.z); for (let j = 0; j < p.h; j++) for (let i = 0; i < p.w; i++) { const k = (j * p.w + i) * 4; if (p.rgba[k + 3] > 127) put(x + i, y + j, d + 0.06 + (p.h - j) / S * 0.5, 0x1000000 + (p.rgba[k] << 16 | p.rgba[k + 1] << 8 | p.rgba[k + 2])); } } else { const [e, n] = turn(q.e, q.n, h), k = q.rows.length, w = q.rows[0].length, x = Math.round(cell.px + e * S - w / 2), y = Math.round(cell.py - (n * SE + q.z * CE) * S), d = depth(n, q.z);
    q.rows.forEach((r, j) => [...r].forEach((ch, i) => { if (ch !== '.') put(x + i, y - k + j, d + (k - j - 0.5) / S / CE * SE + 0.02, colour(q.mat, +ch)); })); }
  /* only what stands before the goods on a lane: lane = [e0, e1, middle, height] over the working top z */
  if (o.lane) { const [e0, e1, c, z0, hh, half] = o.lane, V = bag(); box(V, e0, e1, c - (half || 0.24), c + (half || 0.24), z0 + 0.004, z0 + hh, 'wfFit'); const v = render(V, h, cell, { clean: false, zb: true }).zb; for (let i = 0; i < W * H; i++) if (v[i] < -1e8 || zb[i] <= v[i] + 0.004) ink[i] = 0; }
  if (o.clean !== false) tidy(ink, W, H, o.min || 3);
  const rgba = new Uint8Array(W * H * 4); ink.forEach((c, i) => { if (c) rgba.set([c >> 16 & 255, c >> 8 & 255, c & 255, 255], i * 4); });
  return { w: W, h: H, px: cell.px, py: cell.py, rgba, zb: o.zb && zb }; }

/* no dots: a patch of one colour smaller than `min` pixels takes the colour it shares most edge with (the carry kit's rule) */
function tidy(ink, W, H, min) { const at = []; for (let s = 0; s < W * H; s++) if (ink[s]) at.push(s); const id = new Int32Array(W * H).fill(-1); for (let round = 0; round < 24; round++) { for (const s of at) id[s] = -1; let changed = false;
  for (const s of at) { if (!ink[s] || id[s] >= 0) continue; const px = [s], c = ink[s]; id[s] = s; for (let q = 0; q < px.length; q++) { const i = px[q]; for (const j of [i - 1, i + 1, i - W, i + W, i - W - 1, i - W + 1, i + W - 1, i + W + 1]) if (ink[j] === c && id[j] < 0) { id[j] = s; px.push(j); } }
    if (px.length >= min) continue; const v = new Map(); for (const i of px) [i - 1, i + 1, i - W, i + W].forEach((j) => { if (ink[j] && ink[j] !== c) v.set(ink[j], (v.get(ink[j]) || 0) + 1); });
    if (!v.size) { for (const i of px) ink[i] = 0; changed = true; continue; } const to = [...v].sort((a, b) => b[1] - a[1] || a[0] - b[0])[0][0]; for (const i of px) ink[i] = to; changed = true; }
  if (!changed) return; } }
module.exports = { tidy, depth, S, SE, CE, DIRS, turn, project, bag, face, box, bar, drum, stamp, render };
