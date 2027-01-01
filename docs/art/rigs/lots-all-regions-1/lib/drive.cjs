'use strict';
/* drive.cjs: a gravel drive laid on the squares. Flat on the ground, so it is painted and not built: every pixel asks where on the piece it lies.
   e east, n north, in metres from the middle, as in cell 4; cell k is turned by 45 (k - 4) degrees clockwise. 3 m wide, wheels 1.5 m apart */
const P = require('./place.cjs'), { hsh, rgb } = require('../../st-peters-village-1/lib/scene.cjs'), { vn } = P, DEPTH = 20.57;
const G = ['#7a6c56', '#8b7c64', '#9a8a70', '#a99a80', '#b8aa90'].map(rgb);
/* each piece: squares, and where(e, n) -> [how far inside the edge in metres, how far across from the middle line, along] or null */
const HALF = 1.5, MID = 6, TAIL = 1.5, ARC = MID * Math.PI / 2, LONG = ARC + 2 * TAIL;
/* the bend lies on 9 x 9 squares: in at the south end 3 m left of the middle, a quarter turn of 6 m round (3, -3), out to the east 3 m north of the middle.
   along(e, n) -> [how far along, how far to the inner side of the middle line] */
const along = (e, n) => n < -3 ? [n + 4.5, e + 3] : e > 3 ? [TAIL + ARC + e - 3, 3 - n] : [TAIL + Math.atan2(n + 3, 3 - e) * MID, MID - Math.hypot(3 - e, n + 3)];
/* drive(t) follows a truck through the bend: the front axle keeps 0.35 m outside the middle, the back axle is pulled after it. Every wheel, as [along, inner side] */
function drive(t) { const R = MID + 0.35, pts = [], out = []; for (let i = 0; i < 400; i++) pts.push([3 - R, -3 - 12 + i * 0.03]); for (let i = 0; i <= 400; i++) { const a = i / 400 * Math.PI / 2; pts.push([3 - R * Math.cos(a), -3 + R * Math.sin(a)]); } for (let i = 1; i < 400; i++) pts.push([3 + i * 0.03, -3 + R]); let b = [pts[0][0], pts[0][1] - t.base]; for (const f of pts) { const L = Math.hypot(f[0] - b[0], f[1] - b[1]), u = [(f[0] - b[0]) / L, (f[1] - b[1]) / L]; b = [f[0] - u[0] * t.base, f[1] - u[1] * t.base]; for (const c of [f, b]) for (const s of [-1, 1]) out.push(along(c[0] - u[1] * s * t.track / 2, c[1] + u[0] * s * t.track / 2)); } return out; }
/* the inner edge is laid where the longest truck's wheels need it, driven either way, and eased back to 1.5 m at both ends */
const LONGEST = { base: 4.4, track: 2.0 }, EDGE = (() => { const N = 48, a = new Array(N + 1).fill(HALF); for (const [s, x] of drive(LONGEST)) for (const q of [s, LONG - s]) { const i = Math.round(q / LONG * N); if (i >= 0 && i <= N) a[i] = Math.max(a[i], x + 0.25); } const b = a.map((v, i) => Math.max(v, a[i - 1] || 0, a[i + 1] || 0)); b[0] = b[N] = HALF; return (s) => { const v = Math.max(0, Math.min(N - 1e-6, s / LONG * N)), i = Math.floor(v); return b[i] + (b[i + 1] - b[i]) * (v - i); }; })();
const PIECES = {
  driveStraight: { name: 'Drive, a length of it', sq: [3, 3], open: 'ns', where: (e, n) => [HALF - Math.abs(e), e, n] },
  driveShort: { name: 'Drive, one square long', sq: [3, 1], open: 'ns', where: (e, n) => [HALF - Math.abs(e), e, n] },
  driveBend: { name: 'Drive, a bend', sq: [9, 9], open: 'se', where: (e, n) => { const [s, x] = along(e, n); return [Math.min(HALF + x, EDGE(s) - x), x, s]; } },
  driveMouth: { name: 'Drive, where it meets a road', sq: [7, 3], open: 'ns', where: (e, n) => { const u = Math.max(0, 0.9 - n) / 2.4, w = HALF + 2 * u * u; return [w - Math.abs(e), e, n]; } },
  driveEnd: { name: 'Drive, its end', sq: [3, 3], open: 's', where: (e, n) => [n < 0 ? HALF - Math.abs(e) : HALF - Math.hypot(e, n * 1.05), e, n] },
  parkSquare: { name: 'Place for one car', sq: [3, 5], open: 's', park: true, where: (e, n) => [Math.min(HALF - Math.abs(e), 2.45 - n), e, n] } };
const memo = new Map();
function sprite(key, cell) { const id = key + cell; if (memo.has(id)) return memo.get(id); const M = PIECES[key], a = (cell - 4) * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), [W, D] = M.sq, hw = Math.ceil((Math.abs(c) * W / 2 + Math.abs(s) * D / 2) * 32) + 2, hh = Math.ceil((Math.abs(s) * W / 2 + Math.abs(c) * D / 2) * DEPTH) + 2, w = hw * 2, h = hh * 2, rgba = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = (x - hw + 0.5) / 32, Y = -(y - hh + 0.5) / DEPTH, e = X * c - Y * s, n = X * s + Y * c; if (Math.abs(e) > W / 2 || Math.abs(n) > D / 2) continue; const [inn, off, al] = M.where(e, n), q = vn(x / 7 + 40, y / 5 + 40, 601), q2 = vn(x / 3.2, y / 2.4, 603);
    const ends = M.sq[1] / 2 - Math.abs(n) < 0.3 || (key === 'driveBend' && W / 2 - Math.abs(e) < 0.3) ? 0.4 : 1, rag = 0.1 + (q * 0.24 + q2 * 0.12 - 0.1) * ends; if (inn < rag) continue; const rut = !M.park && Math.abs(Math.abs(off) - 0.75) < 0.27 + (q - 0.5) * 0.2, mid = !M.park && Math.abs(off) < 0.4; if (mid && q > 0.52 && q2 > 0.35) continue;
    let t = rut ? (q2 > 0.66 ? 1 : 0) : q > 0.64 ? 3 : q < 0.3 ? 1 : 2; if (inn < rag + 0.1) t = Math.max(0, t - 1); else if (!rut && q2 > 0.8) t = Math.min(4, t + 1); const j = (y * w + x) * 4; rgba[j] = G[t][0]; rgba[j + 1] = G[t][1]; rgba[j + 2] = G[t][2]; rgba[j + 3] = 255; }
  const o = { w, h, px: hw, py: hh, rgba }; memo.set(id, o); return o; }
/* the least room in metres between any wheel and the edge of the gravel, through the bend and the straight pieces before and after it */
const truck = (t) => Math.min(...drive(t).map(([s, x]) => Math.min(HALF + x, (s < 0 || s > LONG ? HALF : EDGE(s)) - x)), HALF - t.track / 2);
/* chain(at, heading, list): pieces end to end, from a point in squares. 'left' is the bend driven from its other end. Gives [{ key, e, n, cell }] and where it stops */
function chain(e, n, head, list) { const out = []; for (const k of list) { const left = k === 'left', key = left || k === 'right' ? 'driveBend' : k, [W, D] = PIECES[key].sq, cell = left ? head + 2 : head, a = (cell - 4) * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), w = (x, y) => [x * c + y * s, -x * s + y * c], io = key === 'driveBend' ? [[-3, -4.5], [4.5, 3]] : [[0, -D / 2], [0, D / 2]]; if (left) io.reverse(); const p = w(...io[0]), q = w(...io[1]), m = [e - p[0], n - p[1]]; out.push({ key, e: m[0], n: m[1], cell: (cell + 8) % 8 }); e = m[0] + q[0]; n = m[1] + q[1]; if (key === 'driveBend') head += left ? -2 : 2; } return { list: out, e, n, head }; }
module.exports = { PIECES, sprite, truck, chain, LONGEST };
