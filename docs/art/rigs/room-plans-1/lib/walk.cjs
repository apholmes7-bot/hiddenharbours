'use strict';
/* walk.cjs: a storey of the common form as a floor a person can walk on. Everything in house metres. */
const STEP = 0.05, dot = (a, p) => a[0] * p[0] + a[1] * p[1];
const gap = (r, x, y) => [x < r[0] ? r[0] - x : x > r[2] ? x - r[2] : 0, y < r[1] ? r[1] - y : y > r[3] ? y - r[3] : 0];
const near = (r, p) => { const g = gap(r, p[0], p[1]); return Math.hypot(g[0], g[1]); };
const over = (a, b, t) => a[0] < b[2] - t && a[2] > b[0] + t && a[1] < b[3] - t && a[3] > b[1] + t;
/* the rows that stand in a storey: as it is, with one of its sets, or with the festive things */
function variant(s, name) {
  if (!name) return s.rows; if (name === 'festive') return s.rows.concat(s.festive.rows);
  const q = s.sets[name]; return s.rows.filter((r) => !q.takeAway.includes(r.id)).concat(q.rows);
}
const variants = (s) => [null].concat(Object.keys(s.sets), s.festive.rows.length ? ['festive'] : []);
/* the places that go with it: a place goes when its row goes */
function placesOf(s, name) { const have = new Set(variant(s, name).map((r) => r.id)), q = name && name !== 'festive' ? s.sets[name].places : []; return s.places.filter((p) => !p.on || have.has(p.on)).concat(q); }
const within = (s, c) => s.outline.some((P) => { let q = false; P.forEach((a, i) => { const b = P[(i + 1) % P.length]; if ((a[1] > c[1]) !== (b[1] > c[1]) && c[0] < (b[0] - a[0]) * (c[1] - a[1]) / (b[1] - a[1]) + a[0]) q = !q; }); return q; });
/* what lies outside the rooms, as rectangles, and the slanted edges of the outline */
function outside(s) {
  const A = s.rooms.flatMap((r) => r.areas), u = (L) => [...new Set(L)].sort((a, b) => a - b), ax = A.flatMap((a) => [a[0], a[2]]), ay = A.flatMap((a) => [a[1], a[3]]), out = [], B = [Math.min(...ax), Math.min(...ay), Math.max(...ax), Math.max(...ay)], M = 2;
  /* a front that steps back cuts through a room's area: the outline has the last word. A slanted front is kept to by its slanted edge */
  const square = s.outline.filter((P) => P.every((p, i) => { const q = P[(i + 1) % P.length]; return Math.abs(p[0] - q[0]) < 0.01 || Math.abs(p[1] - q[1]) < 0.01; })), whole = square.length === s.outline.length, on = square.flat(), X = u(ax.concat(on.map((p) => p[0]).filter((v) => v > B[0] && v < B[2]))), Y = u(ay.concat(on.map((p) => p[1]).filter((v) => v > B[1] && v < B[3])));
  const inside = (c) => !whole || within(s, c);
  out.push([B[0] - M, B[1] - M, B[2] + M, B[1]], [B[0] - M, B[3], B[2] + M, B[3] + M], [B[0] - M, B[1], B[0], B[3]], [B[2], B[1], B[2] + M, B[3]]);
  /* rooms meet on the middle line of a partition, and some kits leave the partition's thickness between them: a sliver thinner than 0.35 m between two rooms is floor */
  for (let i = 0; i + 1 < X.length; i++) for (let j = 0; j + 1 < Y.length; j++) { const c = [(X[i] + X[i + 1]) / 2, (Y[j] + Y[j + 1]) / 2]; if (A.some((a) => near(a, c) === 0)) { if (!inside(c)) out.push([X[i], Y[j], X[i + 1], Y[j + 1]]); continue; } const thinX = X[i + 1] - X[i] < 0.35, thinY = Y[j + 1] - Y[j] < 0.35, at = (x, y) => A.some((a) => near(a, [x, y]) < 1e-6); if ((thinX && at(X[i], c[1]) && at(X[i + 1], c[1])) || (thinY && at(c[0], Y[j]) && at(c[0], Y[j + 1]))) continue; out.push([X[i], Y[j], X[i + 1], Y[j + 1]]); }
  const slant = []; for (const P of s.outline) P.forEach((p, i) => { const q = P[(i + 1) % P.length]; if (Math.abs(p[0] - q[0]) > 0.05 && Math.abs(p[1] - q[1]) > 0.05) slant.push([p, q]); });
  return { rects: out, slant, bounds: B };
}
const solids = (s, rows) => s.partitions.map((p) => p.rect).concat(s.stairs.map((q) => q.rect), s.holes.map((q) => q.rect), s.fixed.filter((q) => q.blocks).map((q) => q.rect), rows.filter((r) => r.blocks).map((r) => r.rect));
/* the nodes where a body can be: re wide each way across the screen, rn each way up and down it */
function field(plan, s, rows, re, rn) {
  const O = outside(s), S = O.rects.concat(solids(s, rows)), B = O.bounds, W = Math.round((B[2] - B[0]) / STEP) + 1, H = Math.round((B[3] - B[1]) / STEP) + 1, ok = new Uint8Array(W * H).fill(1), rx = (plan.screen.right[0] ? re : rn) - 0.01, ry = (plan.screen.right[0] ? rn : re) - 0.01;
  for (const r of S) for (let j = Math.max(0, Math.floor((r[1] - ry - B[1]) / STEP)); j <= Math.min(H - 1, Math.ceil((r[3] + ry - B[1]) / STEP)); j++) for (let i = Math.max(0, Math.floor((r[0] - rx - B[0]) / STEP)); i <= Math.min(W - 1, Math.ceil((r[2] + rx - B[0]) / STEP)); i++) { const g = gap(r, B[0] + i * STEP, B[1] + j * STEP); if ((g[0] / rx) ** 2 + (g[1] / ry) ** 2 < 1 - 1e-9) ok[j * W + i] = 0; }
  for (const [p, q] of O.slant) for (let i = 0; i < ok.length; i++) if (ok[i]) { const x = (B[0] + (i % W) * STEP - p[0]) / rx, y = (B[1] + ((i / W) | 0) * STEP - p[1]) / ry, dx = (q[0] - p[0]) / rx, dy = (q[1] - p[1]) / ry, t = Math.max(0, Math.min(1, (x * dx + y * dy) / (dx * dx + dy * dy))); if (Math.hypot(x - t * dx, y - t * dy) < 1 + 0.2 / re) ok[i] = 0; }
  return { ok, W, H, B };
}
const point = (F, i) => [F.B[0] + (i % F.W) * STEP, F.B[1] + ((i / F.W) | 0) * STEP];
function nearest(F, p, max, also) { let b = -1, bd = max + 1e-9; const n = Math.ceil(max / STEP) + 1, ci = Math.round((p[0] - F.B[0]) / STEP), cj = Math.round((p[1] - F.B[1]) / STEP); for (let j = Math.max(0, cj - n); j <= Math.min(F.H - 1, cj + n); j++) for (let i = Math.max(0, ci - n); i <= Math.min(F.W - 1, ci + n); i++) { const k = j * F.W + i; if (!F.ok[k] || (also && !also[k])) continue; const q = point(F, k), d = Math.hypot(q[0] - p[0], q[1] - p[1]); if (d < bd) { bd = d; b = k; } } return b; }
/* every node a person comes to from these points */
function flood(F, starts) {
  const seen = new Uint8Array(F.ok.length); let q = []; for (const p of starts) { let i = nearest(F, p, 0.3); if (i < 0) i = nearest(F, p, 0.65); if (i >= 0 && !seen[i]) { seen[i] = 1; q.push(i); } }
  while (q.length) { const n = []; for (const i of q) { const x = i % F.W; for (const j of [x ? i - 1 : -1, x < F.W - 1 ? i + 1 : -1, i - F.W, i + F.W]) if (j >= 0 && j < seen.length && F.ok[j] && !seen[j]) { seen[j] = 1; n.push(j); } } q = n; }
  return seen;
}
/* one step inside a street door */
function inside(plan, s, d, far) {
  const [a, b] = d.line, L = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, n = [(b[1] - a[1]) / L, (a[0] - b[0]) / L], A = s.rooms.flatMap((r) => r.areas), D = far || 0.6, on = (k) => Math.min(...A.map((r) => near(r, [d.at[0] + n[0] * k, d.at[1] + n[1] * k]))), P = (k) => within(s, [d.at[0] + n[0] * k, d.at[1] + n[1] * k]), sign = P(0.3) !== P(-0.3) ? (P(0.3) ? 1 : -1) : on(D) <= on(-D) ? 1 : -1;
  return { at: [d.at[0] + sign * n[0] * D, d.at[1] + sign * n[1] * D], normal: [sign * n[0], sign * n[1]] };
}
const starts = (plan, s) => { const D = s.doors.filter((d) => !d.shut); return D.length ? D.map((d) => inside(plan, s, d, 0.6).at) : s.holes.map((h) => h.arrive); };
const inRoom = (r, p) => r.areas.some((a) => p[0] > a[0] && p[0] < a[2] && p[1] > a[1] && p[1] < a[3]);
/* the order things are drawn in: floors, what hangs on the back wall, then everything that stands, the nearest last; a thing on a table straight after its table */
function drawn(plan, s, rows, strips) {
  const L = rows.map((r, i) => ({ r, i })), out = [], kids = (h) => L.filter((q) => q.r.layer === 'on' && q.r.on === h.r.id).sort((a, b) => dot(plan.screen.down, a.r.at) - dot(plan.screen.down, b.r.at) || a.i - b.i), by = (a, b) => a.r.near - b.r.near || a.i - b.i;
  out.push(...L.filter((q) => q.r.layer === 'floor').sort(by), ...L.filter((q) => q.r.layer === 'wall').sort(by));
  const stand = L.filter((q) => q.r.layer === 'stand' || (q.r.layer === 'on' && !q.r.on)).concat((strips || []).map((t, i) => ({ r: t, i: 1e6 + i, strip: true }))).sort(by); for (const q of stand) { out.push(q); if (!q.strip) out.push(...kids(q)); }
  return out;
}
/* the pixel a row's own point lands on, from the picture's pivot */
const pixel = (plan, s, r, pic) => { const v = [r.at[0] - plan.ground[0], r.at[1] - plan.ground[1]], u = (pic || s.pictures[0] || { pivotZ: 0 }).pivotZ; return [dot(plan.screen.right, v) * 32, dot(plan.screen.down, v) * 0.6427876 * 32 - (r.z - u) * 0.7660444 * 32]; };
module.exports = { STEP, dot, near, over, variant, variants, placesOf, outside, solids, field, point, nearest, flood, within, inside, starts, inRoom, drawn, pixel };
