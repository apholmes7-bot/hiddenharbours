// Can he walk there? A flood over a 2 cm net from the spawn: every area, and every reach point, must be met.
'use strict';
const pip = (x, y, P) => { let c = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const a = P[i], b = P[j]; if ((a[1] > y) !== (b[1] > y) && x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]) c = !c; } return c; };
const segD = (x, y, a, b) => { const dx = b[0] - a[0], dy = b[1] - a[1], L = dx * dx + dy * dy, t = Math.max(0, Math.min(1, L ? ((x - a[0]) * dx + (y - a[1]) * dy) / L : 0)); return Math.hypot(x - a[0] - t * dx, y - a[1] - t * dy); };
const edge = (x, y, P) => { let d = 9; for (let i = 0; i < P.length; i++) d = Math.min(d, segD(x, y, P[i], P[(i + 1) % P.length])); return d; };
module.exports = function reach(w) {
  const S = 0.02, A = w.walk.areas, zAt = (a, x, y) => { if (a.z != null) return a.z; const r = a.ramp, v = r.axis === 'x' ? x : y, t = Math.max(0, Math.min(1, (v - r.a0) / ((r.a1 - r.a0) || 1e-9))); return r.z0 + (r.z1 - r.z0) * t; };
  const on = (a, x, y) => (pip(x, y, a.poly) || edge(x, y, a.poly) <= 0.012) && !(a.holes || []).some((h) => pip(x, y, h) && edge(x, y, h) > 0.012);
  const met = new Map(), go = [], key = (i, j, k) => i + ',' + j + ',' + k;
  const add = (i, j, k) => { const q = key(i, j, k); if (!met.has(q)) { met.set(q, 1); go.push([i, j, k]); } };
  const s = w.walk.spawn, si = Math.round(s.x / S), sj = Math.round(s.y / S); A.forEach((a, k) => { if (a.id === s.area && on(a, si * S, sj * S)) add(si, sj, k); });
  while (go.length) { const [i, j, k] = go.pop(), z = zAt(A[k], i * S, j * S); for (const [di, dj] of [[0, 0], [1, 0], [-1, 0], [0, 1], [0, -1]]) { const x = (i + di) * S, y = (j + dj) * S; A.forEach((a, n) => { if (on(a, x, y) && Math.abs(zAt(a, x, y) - z) <= w.walk.stepTol + 1e-9) add(i + di, j + dj, n); }); } }
  const areas = new Set([...met.keys()].map((q) => A[+q.split(',')[2]].id)), lost = A.filter((a) => !areas.has(a.id)).map((a) => a.id);
  const pts = [...met.keys()].map((q) => q.split(',').map(Number));
  const far = w.interact.filter((o) => !pts.some(([i, j, k]) => A[k].id === o.area && Math.hypot(i * S - o.reach.x, j * S - o.reach.y) <= 0.045)).map((o) => o.id);
  return { lost, far, ok: !lost.length && !far.length };
};