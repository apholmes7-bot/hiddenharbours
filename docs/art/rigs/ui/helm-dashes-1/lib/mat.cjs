'use strict';
// mat: the materials and fittings a dash is built from. All of them are flat stepped tones: a plank is
// a tone with a lit top edge and a shaded seam, never a line drawn round a shape.
const { P, M, Canvas, lcg, rs, step } = require('./px.cjs');
const at = (r, i) => r[Math.max(0, Math.min(r.length - 1, i))];

// long boards, laid across (or upright with o.v). base = the tone most boards wear
function boards(c, x, y, w, h, ramp, o) {
  o = Object.assign({ ph: 18, base: 3, seed: 1, grain: 1, vary: 1, butt: 0 }, o); const r = lcg(o.seed * 7919 + 13);
  c.clip(x, y, w, h, () => {
    const L = o.v ? h : w, T = o.v ? w : h, put = (u, t, lu, lt, col) => (o.v ? c.rect(x + t, y + u, lt, lu, col) : c.rect(x + u, y + t, lu, lt, col));
    for (let t = 0, n = 0; t < T; t += o.ph, n++) {
      const b = o.base + (o.vary && r() < 0.35 ? (r() < 0.5 ? -1 : 1) : 0), hh = Math.min(o.ph, T - t);
      put(0, t, L, hh, at(ramp, b));
      for (let k = 0, m = Math.round(L / 90 * o.grain); k < m; k++) { const len = 18 + Math.floor(r() * 70), u = Math.floor(r() * L), tt = 3 + Math.floor(r() * Math.max(1, hh - 7)), th = r() < 0.4 ? 2 : 1, up = r() < 0.4; put(u, t + tt, len, th, at(ramp, b + (up ? 1 : -1))); if (r() < 0.5) put(u + 6, t + tt + th, Math.max(6, len - 16), 1, at(ramp, b + (up ? 1 : -1))); }
      put(0, t, L, 1, at(ramp, b + 1)); put(0, t + hh - 1, L, 1, at(ramp, b - 2));
      if (o.butt) for (let u = 40 + Math.floor(r() * o.butt); u < L; u += o.butt + Math.floor(r() * o.butt * 0.5)) { put(u, t + 1, 1, hh - 2, at(ramp, b - 2)); put(u + 1, t + 1, 1, hh - 2, at(ramp, b + 1)); for (const d of [-5, 5]) { put(u + d, t + 4, 2, 2, at(ramp, b - 2)); put(u + d, t + hh - 7, 2, 2, at(ramp, b - 2)); } }
    }
  });
}
// a moulded shell: rounded, a broad highlight along the top, the turn of the edge in shade
function moulded(c, x, y, w, h, r, ramp, o) {
  o = Object.assign({ base: 4, foot: 10 }, o); const b = o.base;
  c.rrect(x, y, w, h, r, at(ramp, b - 1));
  c.rrect(x, y, w - 3, h - 3, r, at(ramp, b));
  c.rrect(x, y, w - 3, 6, Math.min(r, 3), at(ramp, b + 1)); c.rect(x + r, y, w - 2 * r, 2, at(ramp, b + 2));
  c.rect(x, y + r, 2, h - 2 * r, at(ramp, b + 1));
  if (o.foot) { c.rect(x + 2, y + h - 3 - o.foot, w - 5, o.foot, at(ramp, b - 1)); c.rect(x + 4, y + h - 6, w - 9, 3, at(ramp, b - 2)); }
}
// a flat raised plate with a lit top and left, a shaded foot and right
function plate(c, x, y, w, h, r, ramp, b, o) {
  o = o || {}; const e = o.edge || 2;
  c.rrect(x, y, w, h, r, at(ramp, b - 1)); c.rrect(x, y, w - e, h - e, r, at(ramp, b + 1)); c.rrect(x + e, y + e, w - 2 * e, h - 2 * e, Math.max(0, r - 1), at(ramp, b));
}
// a sunk well: shade under the top and left edge, light on the foot
function well(c, x, y, w, h, r, ramp, b, o) {
  o = o || {}; const e = o.edge || 2;
  c.rrect(x, y, w, h, r, at(ramp, b + 2)); c.rrect(x, y, w - 1, h - 1, r, at(ramp, b - 1)); c.rrect(x + e, y + e, w - e - 1, h - e - 1, Math.max(0, r - 1), at(ramp, b));
}
function door(c, x, y, w, h, ramp, b, o) {   // a joiner's door: frame, a sunk field, a brass pull
  o = o || {}; plate(c, x, y, w, h, 1, ramp, b); const m = o.m || 6;
  if (w > 26 && h > 18) { c.rect(x + m, y + m, w - 2 * m, h - 2 * m, at(ramp, b - 1)); c.rect(x + m, y + m, w - 2 * m, 2, at(ramp, b - 2)); c.rect(x + m, y + h - m - 1, w - 2 * m, 1, at(ramp, b + 1)); }
  if (o.pull !== 0) { const px = o.pull === 'l' ? x + 3 : x + w - 8; if (h > 24) { c.rect(px, y + (h >> 1) - 4, 3, 8, P.BRASS[3]); c.rect(px + 1, y + (h >> 1) + 2, 3, 3, P.BRASS[1]); } }
}
function drawer(c, x, y, w, h, ramp, b) { plate(c, x, y, w, h, 1, ramp, b); const m = x + (w >> 1); c.rect(m - 7, y + (h >> 1) - 1, 14, 3, P.BRASS[3]); c.rect(m - 7, y + (h >> 1) + 2, 14, 1, P.BRASS[0]); }
function screw(c, x, y, ramp) { const r = ramp || P.CHR; c.rect(x - 1, y - 2, 3, 5, r[2]); c.rect(x - 2, y - 1, 5, 3, r[2]); c.rect(x - 1, y - 1, 2, 2, r[4]); c.rect(x, y + 1, 2, 1, r[1]); }
function bolt(c, x, y, ramp, b) { c.rect(x - 2, y - 1, 5, 4, at(ramp, b - 1)); c.rect(x - 1, y - 2, 3, 5, at(ramp, b - 1)); c.rect(x - 1, y - 1, 3, 2, at(ramp, b + 2)); }
// painted steel: plates, weld seams proud of them, chips down to primer and rust
function steel(c, x, y, w, h, ramp, b, o) {
  o = Object.assign({ seams: [], chips: 0, seed: 3 }, o); c.rect(x, y, w, h, at(ramp, b));
  for (const s of o.seams) { c.rect(s, y, 2, h, at(ramp, b + 1)); c.rect(s + 2, y, 2, h, at(ramp, b - 1)); }
  if (o.chips) chips(c, x, y, w, h, o.chips, o.seed, ramp, b);
}
function blob(c, x, y, w, h, col, seed) { const r = lcg(seed); let a = Math.floor(w * 0.15), e = Math.floor(w * 0.2); for (let v = 0; v < h; v += 2) { c.rect(x + a, y + v, Math.max(3, w - a - e), Math.min(2, h - v), col); a = Math.max(0, Math.min(w >> 2, a + Math.floor(r() * 5) - 2)); e = Math.max(0, Math.min(w >> 2, e + Math.floor(r() * 5) - 2)); } }
function chips(c, x, y, w, h, n, seed, ramp, b) { const r = lcg(seed * 31 + 7); for (let i = 0; i < n; i++) { const cw = 8 + Math.floor(r() * 20), ch = 4 + Math.floor(r() * 5) * 2, cx = x + Math.floor(r() * (w - cw)), cy = y + Math.floor(r() * (h - ch)), s = Math.floor(r() * 1e6); blob(c, cx - 2, cy - 2, cw + 4, ch + 4, at(ramp, b + 2), s); blob(c, cx, cy, cw, ch, M.RUSTP[1], s); if (ch > 6) blob(c, cx + 3, cy + 2, cw - 6, ch - 4, M.RUSTP[2], s + 1); if (r() < 0.5) c.rect(cx + (cw >> 1), cy + ch, 2, 6 + Math.floor(r() * 10), M.RUSTP[1]); } }
// the window sill and the feet of the posts, rows 0 to 7
function sill(c, x0, x1, ramp, b, posts, o) {
  o = o || {}; const g = o.gasket || M.IRON;
  c.rect(x0, 0, x1 - x0, 8, at(ramp, b)); c.rect(x0, 0, x1 - x0, 2, g[2]); c.rect(x0, 2, x1 - x0, 2, at(ramp, b + 2)); c.rect(x0, 6, x1 - x0, 2, at(ramp, b - 1));
  const pr = o.pr || ramp, pb = o.pb == null ? b + 1 : o.pb;
  c.as('post', () => { for (const [px, pw, lean] of posts) { const L = lean || 0;
    c.poly([[px + L, 0], [px + pw + L, 0], [px + pw, 8], [px, 8]], at(pr, pb)); c.poly([[px + L, 0], [px + 3 + L, 0], [px + 3, 8], [px, 8]], at(pr, pb + 1)); c.poly([[px + pw - 3 + L, 0], [px + pw + L, 0], [px + pw, 8], [px + pw - 3, 8]], at(pr, pb - 2));
    c.rect(px - 4, 5, pw + 8, 3, at(pr, pb - 1)); c.rect(px - 4, 5, pw + 8, 1, at(pr, pb + 1)); } });
}
// posts from a rig's own panes: [[x0,x1],...] in metres about the hub, at s strip px a metre
function postsOf(panes, hub, s, o) { o = o || {}; const X = (m) => rs(640 + (m - hub) * s), out = [], n = panes.length;
  for (let i = 0; i + 1 < n; i++) { const a = X(panes[i][1]), b = X(panes[i + 1][0]); out.push([a, Math.max(o.min || 10, b - a), o.lean ? Math.round(o.lean * (i + 1 - n / 2) / n * 2) : 0]); }
  if (!o.noEnds) { const e = o.end || 22; out.unshift([X(panes[0][0]) - e, e, -(o.lean || 0)]); out.push([X(panes[n - 1][1]), e, o.lean || 0]); } return out; }
// a paper chart on a table top seen edge on, a mug, a cushion, a rail: the things that tell the room
function chartSheet(c, x, y, w, h) { c.rect(x, y, w, h, P.PAPER[3]); c.rect(x, y, w, 2, P.PAPER[4]); c.rect(x, y + h - 2, w, 2, P.PAPER[1]); blob(c, x + 4, y + 4, Math.floor(w * 0.34), h - 8, P.PAPER[2], x + 5); blob(c, x + Math.floor(w * 0.55), y + 5, Math.floor(w * 0.34), h - 10, P.WATER[2], x + 9); c.line(x + w * 0.36, y + h - 6, x + w * 0.8, y + 5, 2, P.GRAPH[5]); }
function cushion(c, x, y, w, h, ramp, n) { n = n || 1; for (let i = 0; i < n; i++) { const a = x + Math.floor(i * w / n), b = x + Math.floor((i + 1) * w / n) - 1; c.rrect(a, y, b - a, h, 5, at(ramp, 1)); c.rrect(a, y, b - a - 2, h - 3, 5, at(ramp, 3)); c.rrect(a + 2, y, b - a - 6, 4, 2, at(ramp, 4)); c.rrect(a + 4, y + 6, b - a - 10, Math.max(3, h - 12), 3, at(ramp, 2)); } }
function rail(c, x0, y0, x1, y1, w, ramp) { const r = ramp || P.CHR; c.line(x0, y0, x1, y1, w, r[3]); const v = Math.abs(y1 - y0) > Math.abs(x1 - x0); if (v) { c.line(x0 - (w >> 1), y0, x1 - (w >> 1), y1, 2, r[4]); c.line(x0 + (w >> 1), y0, x1 + (w >> 1), y1, 1, r[1]); } else { c.line(x0, y0 - (w >> 1), x1, y1 - (w >> 1), 2, r[4]); c.line(x0, y0 + (w >> 1), x1, y1 + (w >> 1), 1, r[1]); } }
function mug(c, x, y, ramp) { c.rect(x, y, 14, 15, at(ramp, 2)); c.rect(x, y, 3, 15, at(ramp, 4)); c.rect(x + 11, y, 3, 15, at(ramp, 1)); c.rect(x, y, 14, 2, at(ramp, 4)); c.rect(x + 14, y + 3, 4, 2, at(ramp, 2)); c.rect(x + 16, y + 3, 2, 8, at(ramp, 2)); c.rect(x + 14, y + 9, 4, 2, at(ramp, 1)); }
function rope(c, x, y, w, h, n) { const r = M.ROPE; for (let i = 0; i < n; i++) { const d = i * Math.floor(h / (n + 1)); c.ellipse(x + w / 2, y + h - 4 - d, w / 2 - i * 2, 5, r[1]); c.ellipse(x + w / 2, y + h - 6 - d, w / 2 - i * 2 - 1, 4, r[3]); c.ellipse(x + w / 2, y + h - 6 - d, w / 2 - i * 2 - 7, 2, r[1]); } }
// a crack, stepped, with a pale lip; a hole torn in a panel with a wire hanging out of it
function crack(c, x0, y0, x1, y1, seed, dark, light) { const r = lcg(seed), p = [[x0, y0]]; for (let i = 1; i < 6; i++) p.push([x0 + (x1 - x0) * i / 6 + (r() - 0.5) * 12, y0 + (y1 - y0) * i / 6 + (r() - 0.5) * 12]); p.push([x1, y1]); for (let i = 0; i < 6; i++) { c.line(p[i][0] + 1, p[i][1] + 2, p[i + 1][0] + 1, p[i + 1][1] + 2, 2, light); c.line(p[i][0], p[i][1], p[i + 1][0], p[i + 1][1], 2, dark); } }
function torn(c, x, y, w, h, seed, lip, hole) { blob(c, x - 3, y - 3, w + 6, h + 6, lip, seed); blob(c, x, y, w, h, hole || M.IRON[0], seed); const cx = x + (w >> 1); c.line(cx, y + h - 4, cx + 5, y + h + 8, 2, P.RED[2]); c.line(cx + 5, y + h + 8, cx + 2, y + h + 16, 2, P.RED[2]); c.line(cx - 6, y + h - 4, cx - 9, y + h + 11, 2, P.BRASS[3]); }
function splinter(c, x, y, w, seed, ramp) { const r = lcg(seed); let yy = y; for (let i = 0; i < w; i += 8) { c.rect(x + i, yy, 9, 3, at(ramp, 0)); c.rect(x + i, yy + 3, 9, 2, at(ramp, 6)); yy += Math.floor(r() * 5) - 2; } }
module.exports = { at, boards, moulded, plate, well, door, drawer, screw, bolt, steel, blob, chips, sill, postsOf, chartSheet, cushion, rail, mug, rope, crack, torn, splinter };
