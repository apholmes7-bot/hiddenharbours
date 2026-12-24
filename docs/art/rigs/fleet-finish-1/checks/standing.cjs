// Is there room to stand between the seat and the wheel? Each figure stands upright and still, facing forward; her depth at every
// 5 cm of height is held against the seat behind and against the wheel and the console before, over the middle 0.4 m of her width.
'use strict';
const S = 0.05, N = 40, X = 0.20;
const slices = (polys) => { const lo = Array(N).fill(9), hi = Array(N).fill(-9); for (const v of polys) for (let k = 1; k + 1 < v.length; k++) { const [A, B, D] = [v[0], v[k], v[k + 1]], len = (P) => Math.hypot(P[0] - A[0], P[1] - A[1], P[2] - A[2]), n = Math.max(1, Math.ceil(Math.max(len(B), len(D)) / 0.02));
  for (let i = 0; i <= n; i++) for (let j = 0; i + j <= n; j++) { const q = [0, 1, 2].map((t) => A[t] + (B[t] - A[t]) * i / n + (D[t] - A[t]) * j / n), z = Math.floor(q[2] / S + 1e-6); if (Math.abs(q[0]) <= X && z >= 0 && z < N) { lo[z] = Math.min(lo[z], q[1]); hi[z] = Math.max(hi[z], q[1]); } } } return { lo, hi }; };
let bodies = null;
module.exports = function standing(H, G, C) {
  bodies = bodies || C.CAST.map((k) => { const p = []; for (let i = 0; i < 4; i++) for (const f of C.posed(C.evalClip('idle', i / 4, k, {}), C.buildOf(k))) p.push(f.v); return slices(p); });
  const a = H.walk().anchors, seatY = (a.helmSeat || a.helm).y, hub = a.wheel, z0 = a.pilot.z, mid = (seatY + hub.y) / 2, down = (v) => v.map((p) => [p[0], p[1], p[2] - z0]), my = (v) => v.reduce((s, p) => s + p[1], 0) / v.length;
  const F = H.faceList({}).filter((f) => f.lv !== H.LV.rigging).map((f) => down(f.v)), seat = slices(F.filter((v) => my(v) < mid && my(v) > seatY - 0.45)).hi;
  const front = slices(F.filter((v) => my(v) > mid && my(v) < hub.y + 1).concat([0, 15, 30, 45].flatMap((d) => G.wheelFaces(d).map((f) => down(f.v))))).lo;
  const room = bodies.map((b) => { let min = -9, max = 9; for (let i = 1; i < N; i++) if (b.hi[i] > -8) { if (seat[i] > -8) min = Math.max(min, seat[i] - b.lo[i]); if (front[i] < 8) max = Math.min(max, front[i] - b.hi[i]); } return max - min; });
  return { free: room.filter((r) => r >= 0).length, of: room.length, worst: Math.min(...room) };
};
