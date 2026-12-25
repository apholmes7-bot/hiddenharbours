'use strict';
/* house.cjs: the big shapes of a building, given in metres and laid in the right order with their snow and their surfaces.
   x is east of the middle of the front, n north of the front wall, z up. Paint back to front: far slope, near slope, ridge, then what stands on it, then the wall. */
const A = require('./painter.cjs'), { F, c, PX, GY, UZ } = A;
const LAY = { shingle: F.shingle, seam: F.seam, ribbed: F.ribbed, membrane: F.membrane };
/* a slope between two rows. kind: shingle | seam | ribbed | membrane */
function lay(L, r, m, key, snow) { LAY[m.kind || 'shingle'](L, r, Object.assign({ key, ramp: 'cedar', step: 3 }, m)); if (snow !== false) F.snowOn(L, r, Object.assign({ key, edge: Math.max(3, Math.min(8, Math.round((r.y1 - r.y0) / 12))) }, m.pitch ? { pitch: m.pitch } : {}, m.kind === 'membrane' ? { flat: true } : {})); }
/* a roof whose ridge runs east and west. o: x0 x1 n0 depth eave ridge, over (eave past the wall), end (past the gables), near/far materials, cap [ramp, step] */
function roofEW(L, o) { const over = o.over == null ? .35 : o.over, end = o.end == null ? .3 : o.end, n0 = o.n0 || 0, half = o.at != null ? o.at : o.depth / 2, rise = (o.ridge - o.eave) / half, back = o.depth - half, fall = (o.ridge - (o.back == null ? o.eave : o.back)) / back;
  const x0 = L.at(o.x0 - end)[0], x1 = L.at(o.x1 + end)[0], yE = L.at(0, n0 - over, o.eave - rise * over)[1], yR = L.at(0, n0 + half, o.ridge)[1], yB = L.at(0, n0 + o.depth + over, o.ridge - fall * (back + over))[1], out = { x0, x1, eave: yE, ridge: yR, far: yB };
  if (yB < yR - 1) { L.slope(n0 + o.depth, o.back == null ? o.eave : o.back, -fall); lay(L, { x0, x1, y0: yB, y1: yR }, Object.assign({}, o.near, o.far || { step: (o.near.step || 3) - 1 }), o.key + 'F'); }
  L.slope(n0, o.eave, rise); lay(L, { x0, x1, y0: yR, y1: yE }, o.near, o.key + 'N'); const cap = o.cap || [o.near.ramp || 'cedar', (o.near.step || 3) + 2]; L.day.rect(x0, yR - 2, x1 - x0, 4, c(cap[0], cap[1])); L.day.rect(x0, yR + 2, x1 - x0, 1, c(cap[0], cap[1] - 3)); L.snow.rect(x0, yR - 3, x1 - x0, 5, c('snow', 5));
  L.day.rect(x0, yE - 1, x1 - x0, 2, c(cap[0], cap[1] - 2)); out.rise = rise; return out; }
/* a roof whose gable looks at the player. o: x (ridge) half n0 depth eave ridge over end */
function roofNS(L, o) { const over = o.over == null ? .35 : o.over, end = o.end == null ? .3 : o.end, n0 = o.n0 || 0, rise = (o.ridge - o.eave) / o.half, x = L.at(o.x)[0], w = Math.round((o.half + over) * PX), long = Math.round((o.depth + 2 * end) * GY), yR = L.at(0, n0 - end, o.ridge)[1] - long, yE = L.at(0, n0 - end, o.eave - rise * over)[1] - long, m = o.near || {};
  L.side(o.x, o.ridge, rise); F.side(L, { ridge: x, eave: x - w, top: [yR, yE], long }, (t, r) => lay(t, r, m, o.key + 'W')); L.side(o.x, o.ridge, -rise); F.side(L, { ridge: x, eave: x + w, top: [yR, yE], long, dim: 1 }, (t, r) => lay(t, r, m, o.key + 'E'));
  return { x, w, ridge: yR + long, eave: yE + long, top: yR, rise }; }
/* the wall under a gable, and its bargeboards */
function gable(L, o, wall) { const n0 = o.n0 || 0, a = L.at(o.x - o.half, n0, 0), b = L.at(o.x + o.half, n0, 0), e = L.at(0, n0, o.eave)[1], r = L.at(o.x, n0, o.ridge); L.front(n0); const pts = [[a[0], e], [r[0], r[1]], [b[0], e], [b[0], a[1]], [a[0], a[1]]]; L.clip(L.mask(t => t.poly(pts, 1))); wall(L, a[0], r[1], b[0] - a[0], a[1] - r[1]); L.clip(null); return { x: a[0], y: r[1], w: b[0] - a[0], h: a[1] - r[1], eave: e, foot: a[1] }; }
function barge(L, roof, ramp, step, t = 4) { const e = roof.eave, r = roof.ridge; L.day.line(roof.x - roof.w, e, roof.x, r, c(ramp, step), t); L.day.line(roof.x, r, roof.x + roof.w - t + 1, e, c(ramp, step - 1), t); }
/* the front wall as a rectangle in pixels; sets the surface */
function wall(L, o) { const n0 = o.n0 || 0; L.front(n0); const a = L.at(o.x0, n0, o.z0 || 0), b = L.at(o.x1, n0, o.z1); return { x: a[0], y: b[1], w: b[0] - a[0], h: a[1] - b[1], foot: a[1] }; }
/* the usual working wall of this shore: silver shingle above, tarred boards below, a stone or concrete foot */
function shoreWall(L, r, o = {}) { const foot = o.foot == null ? 8 : o.foot, tar = o.tar == null ? 26 : o.tar, key = o.key || 'sw' + r.x; F.boards(L, r.x, r.y, r.w, r.h - tar - foot, o.ramp || 'cedar', o.step == null ? 4 : o.step, { shingled: true, course: 7, key, under: o.under == null ? 6 : o.under, damp: 0 });
  if (tar) { F.boards(L, r.x, r.foot - foot - tar, r.w, tar, 'tarred', 3, { course: 9, key: key + 't', under: 0, damp: 0 }); L.day.rect(r.x, r.foot - foot - tar, r.w, 2, c('tarred', 5)); } if (foot) F.blocks(L, r.x, r.foot - foot, r.w, foot, o.footRamp || 'conc', 3, { key: key + 'f', bw: 22, bh: foot > 9 ? 7 : foot, damp: 3 }); }
module.exports = { roofEW, roofNS, gable, barge, wall, shoreWall, lay };
