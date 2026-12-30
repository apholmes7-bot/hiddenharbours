'use strict';
// open: what an open boat shows round her console: her own low side with the water above it, and the
// console standing in it. Above her rail the strip is clear and the sea shows.
const { P, M } = require('./px.cjs'), m = require('./mat.cjs'), { at } = m;
// her side seen from inside: rail cap, liner, sole. runs unbroken, so it tiles
function hullside(c, x, w, o) { const y = o.y || 88, h = o.cap || 7, r = o.rail, l = o.liner, b = o.b == null ? 3 : o.b, s = o.sole;
  c.as('cheek', () => { c.rect(x, y, w, h, at(r, o.rb == null ? 3 : o.rb)); c.rect(x, y, w, 2, at(r, (o.rb == null ? 3 : o.rb) + 2)); c.rect(x, y + h - 1, w, 2, at(r, (o.rb == null ? 3 : o.rb) - 2)); c.rect(x, y + h + 1, w, 144 - y - h - 1, at(l, b)); c.rect(x, y + h + 1, w, 5, at(l, b - 2)); if (o.rib) { c.rect(x + 28, y + h + 6, 6, 144 - y - h - 6, at(l, b - 1)); c.rect(x + 28, y + h + 6, 2, 144 - y - h - 6, at(l, b + 1)); } if (s) { const sy = o.soleY || 126; c.rect(x, sy, w, 144 - sy, at(s, 3)); c.rect(x, sy, w, 2, at(s, 1)); c.rect(x, sy + 10, w, 1, at(s, 1)); c.rect(x, sy + 11, w, 1, at(s, 4)); } }); }
// a console standing on the sole: a moulded box, its shadow on the sole
function box(c, x0, x1, ramp, o) { o = Object.assign({ y: 8, r: 14, b: 4, slope: 0 }, o); const y = o.y, w = x1 - x0; c.rect(x0 + 6, 136, w + 10, 8, at(o.shade || M.IRON, 1));
  if (o.slope) { const s = o.slope; c.poly([[x0 + s, y], [x1 - s, y], [x1, 150], [x0, 150]], at(ramp, o.b)); c.poly([[x0 + s, y], [x0 + s + 5, y], [x0 + 5, 150], [x0, 150]], at(ramp, o.b + 1)); c.poly([[x1 - s - 6, y], [x1 - s, y], [x1, 150], [x1 - 6, 150]], at(ramp, o.b - 2)); c.rect(x0 + s, y, w - 2 * s, 4, at(ramp, o.b + 2)); c.rect(x0 + s, y + 4, w - 2 * s, 4, at(ramp, o.b + 1)); }
  else m.moulded(c, x0, y, w, 150 - y, o.r, ramp, { base: o.b, foot: 0 }); }
// a leg of the canvas top or the hard top, straight down past the console
function leg(c, x, w, y0, y1, ramp) { const r = ramp || P.CHR; c.as('post', () => { c.rect(x, y0, w, y1 - y0, r[3]); c.rect(x, y0, 2, y1 - y0, r[5] || r[4]); c.rect(x + w - 2, y0, 2, y1 - y0, r[1]); c.rrect(x - 4, y1 - 5, w + 8, 5, 2, r[2]); c.rect(x - 2, y1 - 5, w + 4, 2, r[4]); }); }
// a glass wing or low screen standing on the console's edge
function glass(c, pts, o) { o = o || {}; const g = o.ramp || M.GLASS; c.poly(pts, g[o.b == null ? 2 : o.b]); let x0 = 1e9, x1 = -1e9; for (const p of pts) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); } c.line(pts[0][0], pts[0][1], pts[1][0], pts[1][1], 3, o.edge || P.CHR[3]); }
// one side of an inflatable, seen from its own pod: a fat soft bolster with patches, a grab line and a seam
function tube(c, x, w, y, ramp, o) { o = o || {}; const h = 144 - y + 40; c.as('cheek', () => { const n = 7, tone = [4, 6, 5, 4, 3, 2, 1], r = Math.min(62, w >> 1); c.rrect(x, y, w, h, r, at(ramp, 1)); c.clip(x, y, w, h, () => { let yy = y; const hs = [6, 14, 20, 26, 24, 22, 30]; for (let i = 0; i < n; i++) { for (let v = 0; v < hs[i] && yy < 144; v++, yy++) { const q = yy - y, ins = q < r ? r - Math.floor(Math.sqrt(Math.max(0, r * r - (r - q) * (r - q)))) : 0; c.rect(x + ins, yy, w - 2 * ins, 1, at(ramp, tone[i])); } } });
    const g = x + (o.seam || w >> 1); c.rect(g, y + 1, 4, 144 - y, at(ramp, 2)); c.rect(g + 4, y + 1, 2, 144 - y, at(ramp, 5));
    for (const px of o.patch || []) { c.rrect(x + px, y + 42, 40, 22, 6, P.RUBBER[2]); c.rrect(x + px + 1, y + 42, 37, 19, 6, P.RUBBER[4]); c.rrect(x + px + 8, y + 47, 24, 9, 4, P.RUBBER[1]); }
    if (o.line) { const L = o.line; for (let i = 0; i + 1 < L.length; i++) { const a = x + L[i], b = x + L[i + 1], mid = (a + b) / 2; c.line(a, y + 20, mid, y + 32, 3, M.ROPE[3]); c.line(mid, y + 32, b, y + 20, 3, M.ROPE[3]); } for (const l of L) { c.rrect(x + l - 6, y + 14, 12, 12, 3, P.RUBBER[3]); c.rect(x + l - 4, y + 15, 7, 2, P.RUBBER[5]); } } }); }
// one of her tubes from the coxswain's place: it rises out of the foot of the strip and runs away
// forward, thinner as it goes, to pass behind the pod. dir -1 port, 1 starboard; x0 is its outer end
function sweep(c, x0, len, dir, ramp, o) { o = o || {}; const X = (i) => (dir < 0 ? x0 + i : x0 + len - 1 - i), top = (t) => 146 - 124 * Math.pow(t, 0.62), th = (t) => 118 - 66 * t, tone = [5, 6, 5, 4, 3, 2, 1], lim = [0.05, 0.16, 0.30, 0.50, 0.70, 0.88, 1];
  c.as('cheek', () => { for (let i = 0; i < len; i++) { const t = i / (len - 1), y = top(t), h = th(t); let a = y; for (let k = 0; k < 7; k++) { const b = y + h * lim[k]; c.rect(X(i), Math.round(a), 1, Math.round(b) - Math.round(a), at(ramp, tone[k])); a = b; } }
    const P2 = (t, q) => [X(Math.round(t * (len - 1))), top(t) + th(t) * q];
    for (const t of o.seams || [0.42, 0.8]) for (let q = 0; q < 1; q += 0.02) { const [a, b] = P2(t + q * 0.05, q); c.rect(a, b, 4, 3, at(ramp, 2)); }
    const L = o.line || [0.22, 0.45, 0.68, 0.9]; for (let i = 0; i + 1 < L.length; i++) { const a = P2(L[i], 0.2), b = P2(L[i + 1], 0.2), k = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 11]; c.line(a[0], a[1], k[0], k[1], 3, M.ROPE[3]); c.line(k[0], k[1], b[0], b[1], 3, M.ROPE[3]); } for (const l of L) { const p = P2(l, 0.2); c.rrect(Math.round(p[0]) - 6, Math.round(p[1]) - 6, 12, 12, 3, P.RUBBER[3]); c.rect(Math.round(p[0]) - 4, Math.round(p[1]) - 5, 7, 2, P.RUBBER[5]); }
    for (const l of o.rub || [0.3, 0.6]) { const p = P2(l, 0.62); c.poly([[p[0] - 20, p[1] + 7 * -dir * 1], [p[0] + 20, p[1] - 7 * -dir], [p[0] + 20, p[1] - 7 * -dir + 12], [p[0] - 20, p[1] + 7 * -dir + 12]], P.RUBBER[3]); } }); }
module.exports = { sweep, hullside, box, leg, glass, tube };
