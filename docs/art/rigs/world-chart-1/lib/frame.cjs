'use strict';
/* frame.cjs: arithmetic on the shared frame: who touches whom, how long a line is, how long a boat takes. */
const { R, BOATS } = require('../world.cjs');
const list = Object.values(R), w = r => r.rect[2] - r.rect[0], h = r => r.rect[3] - r.rect[1];
const long = p => { let s = 0; for (let i = 0; i + 1 < p.length; i++) s += Math.hypot(p[i + 1][0] - p[i][0], p[i + 1][1] - p[i][1]); return s; };
const minutes = (m, v) => m / v / 60;
const OTHER = { n: 's', s: 'n', e: 'w', w: 'e' };
/** the line a side stands on */
const line = (r, side) => ({ w: r.rect[0], s: r.rect[1], e: r.rect[2], n: r.rect[3] })[side];
/** every shared edge longer than nothing, found from the rectangles alone */
function edges() { const o = []; for (const a of list) for (const b of list) { if (a === b) continue;
  if (a.rect[2] === b.rect[0]) { const f = Math.max(a.rect[1], b.rect[1]), t = Math.min(a.rect[3], b.rect[3]); if (t > f) o.push({ a: a.id, b: b.id, side: 'e', at: a.rect[2], from: f, to: t }); }
  if (a.rect[3] === b.rect[1]) { const f = Math.max(a.rect[0], b.rect[0]), t = Math.min(a.rect[2], b.rect[2]); if (t > f) o.push({ a: a.id, b: b.id, side: 'n', at: a.rect[3], from: f, to: t }); } } return o; }
/** a point so many metres along a way */
function along(p, d) { for (let i = 0; i + 1 < p.length; i++) { const L = Math.hypot(p[i + 1][0] - p[i][0], p[i + 1][1] - p[i][1]); if (d <= L || i + 2 === p.length) { const t = L ? d / L : 0; return [p[i][0] + (p[i + 1][0] - p[i][0]) * t, p[i][1] + (p[i + 1][1] - p[i][1]) * t]; } d -= L; } }
/** how far along a way the nearest place to a point is, and how far off it lies */
function project(p, q) { let best = null, s = 0; for (let i = 0; i + 1 < p.length; i++) { const vx = p[i + 1][0] - p[i][0], vy = p[i + 1][1] - p[i][1], L = Math.hypot(vx, vy) || 1e-9, t = Math.max(0, Math.min(1, ((q[0] - p[i][0]) * vx + (q[1] - p[i][1]) * vy) / (L * L))), off = Math.hypot(q[0] - p[i][0] - vx * t, q[1] - p[i][1] - vy * t); if (!best || off < best.off) best = { off, at: s + t * L }; s += L; } return best; }
const inside = (r, x, y) => x >= r.rect[0] && x <= r.rect[2] && y >= r.rect[1] && y <= r.rect[3];
const where = (x, y) => list.find(r => inside(r, x, y));
module.exports = { list, w, h, long, minutes, OTHER, line, edges, along, project, inside, where, BOATS };
