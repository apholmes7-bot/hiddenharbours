'use strict';
// house: the big wheelhouses are nearly one room, so they share its parts, never its picture. Each dash
// says where her posts come from, how deep her console is, what it is made of and what stands at each hand.
const { P, M } = require('./px.cjs'), m = require('./mat.cjs'), { at } = m;
function lining(c, x, w, o) { c.rect(x, 0, w, 8, at(o.sill || M.CREAMH, 3)); c.as('cheek', () => { c.rect(x, 8, w, 136, at(o.wall, o.wb)); c.rect(x, 8, w, 3, at(o.wall, o.wb - 2)); if (o.tongue) for (let i = 0; i < 64; i += o.tongue) { c.rect(x + i, 11, 2, 80, at(o.wall, o.wb - 1)); c.rect(x + i + 2, 11, 1, 80, at(o.wall, o.wb + 1)); } const d = o.dado || 88; c.rect(x, d, w, 4, at(o.wood, 4)); c.rect(x, d + 4, w, 2, at(o.wood, 1)); c.rect(x, d + 6, w, 138 - d, at(o.wood, 2)); c.rect(x + 30, d + 8, 2, 138 - d, at(o.wood, 1)); c.rect(x + 32, d + 8, 1, 138 - d, at(o.wood, 3)); }); }
// the fittings at either hand; each is counted as cheek
const F = {
  // the head of the companion stair: a dark well, treads, a steel rail round it
  stair(c, x, w, o) { const y = o.y || 30, wd = o.wood || M.JOIN; c.rect(x, y, w, 144 - y, M.IRON[0]); const n = 5; for (let i = 0; i < n; i++) { const ty = y + 20 + i * Math.floor((124 - y) / n), ins = (n - i) * 5; c.rect(x + ins, ty, w - 2 * ins, 6, at(wd, 2 + (i > 2 ? 1 : 0))); c.rect(x + ins, ty, w - 2 * ins, 2, at(wd, 4)); c.rect(x + ins, ty + 6, w - 2 * ins, 3, M.IRON[1]); } m.rail(c, x + 5, y - 4, x + 5, 144, 5); m.rail(c, x + w - 6, y - 4, x + w - 6, 144, 5); m.rail(c, x + 2, y, x + w - 3, y, 6); },
  // a table seen edge on: a chart on it, drawers under
  chart(c, x, w, o) { const y = o.y || 58, wd = o.wood || M.JOIN, k = o.b || 3; c.rect(x, y - 14, w, 16, at(wd, k + 1)); m.chartSheet(c, x + 8, y - 13, w - 16, 12); c.rect(x - 3, y, w + 6, 6, at(wd, k + 2)); c.rect(x - 3, y + 6, w + 6, 2, at(wd, k - 2)); const h = Math.floor((136 - y) / 3); for (let i = 0; i < 3; i++) m.drawer(c, x + 2, y + 9 + i * h, w - 4, h - 3, wd, k); if (o.lamp) { c.rect(x + 10, y - 34, 3, 22, P.BRASS[2]); c.poly([[x + 4, y - 38], [x + 24, y - 38], [x + 30, y - 28], [x + 2, y - 28]], P.BRASS[3]); c.rect(x + 2, y - 30, 28, 2, P.BRASS[1]); } },
  // the buyer's table: a tally book, the slips on their spike, a steel cash box
  slip(c, x, w, o) { const y = 60, wd = M.JOIN; c.rect(x - 3, y, w + 6, 6, wd[5]); c.rect(x - 3, y + 6, w + 6, 2, wd[1]); c.rect(x, y + 8, w, 144, wd[3]); m.drawer(c, x + 3, y + 12, w - 6, 28, wd, 3); m.drawer(c, x + 3, y + 43, w - 6, 34, wd, 3); c.rect(x + 8, y - 10, 46, 10, P.PAPER[3]); c.rect(x + 8, y - 10, 46, 2, P.PAPER[4]); c.rect(x + 29, y - 10, 3, 10, M.RUSTR[1]); c.rect(x + 14, y - 13, 26, 3, P.POP[1]); m.plate(c, x + w - 48, y - 22, 40, 22, 2, M.ALLOY, 2); c.rect(x + w - 32, y - 14, 8, 6, M.IRON[1]); const sx = Math.min(x + 66, x + w - 76); c.rect(sx, y - 38, 2, 38, P.CHR[3]); for (let i = 0; i < 5; i++) c.rect(sx - 9 + (i & 1) * 3, y - 6 - i * 5, 20, 3, P.PAPER[2 + (i & 1) * 2]); },
  bench(c, x, w, o) { const y = o.y || 70, wd = o.wood || M.JOIN; m.cushion(c, x, y - 46, w, 48, o.cloth || M.BLANKET, Math.max(1, Math.round(w / 90))); m.cushion(c, x - 2, y, w + 4, 22, o.cloth || M.BLANKET, 1); c.rect(x, y + 22, w, 122 - y, at(wd, 3)); c.rect(x, y + 22, w, 3, at(wd, 1)); for (let i = 0; i < Math.max(1, Math.round(w / 90)); i++) { const q = Math.floor(w / Math.max(1, Math.round(w / 90))); m.door(c, x + i * q + 4, y + 28, q - 8, 40, wd, 3); } },
  locker(c, x, w, o) { const wd = o.wood || M.JOIN; m.door(c, x, o.y || 14, w, 130, wd, o.b || 3, { m: 9, pull: o.pull || 'l' }); },
  rack(c, x, w, o) { m.plate(c, x, 20, w, 66, 4, P.GRAPH, 2, { edge: 3 }); for (let i = 0; i < 3; i++) { m.well(c, x + 6, 26 + i * 19, w - 12, 15, 2, P.GRAPH, 1); c.rrect(x + 11, 31 + i * 19, 8, 5, 2, i === 1 ? P.GREEN[2] : P.AMB[3]); c.disc(x + w - 16, 33 + i * 19, 5, P.RUBBER.slice(1)); } c.rect(x + 10, 86, 3, 22, P.RUBBER[3]); c.rect(x + w - 14, 86, 3, 32, P.RUBBER[3]); },
  door(c, x, w, o) { c.rect(x, 8, w, 136, at(o.wall || M.CREAMH, 1)); c.rect(x + 8, 12, w - 16, 132, at(o.paint || M.WORKG, 3)); c.rect(x + 8, 12, 3, 132, at(o.paint || M.WORKG, 5)); c.rrect(x + 20, 20, w - 40, 46, 8, at(o.paint || M.WORKG, 1)); c.rrect(x + 23, 23, w - 46, 40, 6, M.GLASS[1]); c.rrect(x + 23, 23, w - 46, 12, 5, M.GLASS[2]); c.rect(x + w - 26, 82, 12, 5, P.BRASS[3]); },
  carpet(c, x, w, o) { c.rect(x, 100, w, 44, M.CARPET[2]); c.rect(x, 100, w, 3, M.CARPET[0]); },
};
// o: { panes, hub, s, wall, wb, wood, topRamp, topB, lip (y of the console's edge), front, x0, x1, port:[...], stbd:[...] }
function room(c, o) {
  const posts = o.posts || m.postsOf(o.panes, o.hub, o.s, { min: o.pmin || 14, end: o.pend || 26, lean: o.lean || 0 });
  m.sill(c, 0, 1280, o.sill || M.CREAMH, 3, posts, { pr: o.pr || o.sill || M.CREAMH, pb: o.pb == null ? 4 : o.pb });
  c.as('cheek', () => { for (const [k, x, w, q] of o.fit || []) F[k](c, x, w, q || {}); });
  const x0 = o.x0, x1 = o.x1, w = x1 - x0, T = o.top || M.IRON, tb = o.topB == null ? 2 : o.topB, y = o.lip || 104, W = o.front || M.JOIN, b = o.fb == null ? 3 : o.fb;
  if (y > 8) { c.rect(x0, 8, w, y - 8, at(T, tb)); c.rect(x0, 8, w, 4, at(T, tb - 1)); c.rect(x0, 12, 3, y - 12, at(T, tb + 1)); if (o.topSeams) for (const s of o.topSeams) { c.rect(s, 12, 2, y - 12, at(T, tb - 1)); c.rect(s + 2, 12, 1, y - 12, at(T, tb + 1)); } }
  // the joiner's edge, then the console's front: doors in a run
  c.rect(x0 - 2, y, w + 4, 7, at(W, b + 1)); c.rect(x0 - 2, y, w + 4, 2, at(W, b + 3)); c.rect(x0 - 2, y + 7, w + 4, 2, at(W, b - 2)); c.rect(x0, y + 9, w, 144, at(W, b - 1));
  if (o.doors !== 0) { const n = o.doors || 8, dw = Math.floor(w / n); for (let i = 0; i < n; i++) m.door(c, x0 + i * dw + 3, y + 12, dw - 6, 144 - y - 9, W, b, { m: 7, pull: i & 1 ? 'l' : 'r' }); }
}
module.exports = { lining, room, F };
