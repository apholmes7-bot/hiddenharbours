'use strict';
/* glass.cjs: a window with goods behind it, painted once for day and night.
   scene(d, w, h, mark): paint the back of the shop first, call mark(), then the goods at the glass.
   By day the back lies two steps down and the goods keep their colours. By night the back is lit and the goods stand dark on it,
   in three steps by how bright they are by day, so an orange is still not a tin. */
const K = require('./core.cjs'), { c, rng } = K;
function pane(L, x, y, w, h, o = {}) { const t = new K.Canvas(w, h), light = o.light || 'cool', top = K.RAMPS[light].length - 1; let back = null; const mark = () => { back = t.d.slice(); };
  t.rect(0, 0, w, h, c('glass', 3)); if (o.scene) o.scene(t, w, h, mark); if (!back) back = t.d.slice();
  const D = L.day, N = L.night;
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const k = j * w + i, v = t.d[k], isBack = v === back[k]; D.set(x + i, y + j, v); if (o.lit === false) continue; const b = K.lum(v); N.set(x + i, y + j, c(light, isBack ? Math.max(3, Math.min(top, top - 3 + Math.round(b / 52))) : b < 70 ? 0 : b < 135 ? 1 : 2)); }
  if (o.sky !== false) { const a = Math.round(w * (o.at == null ? 0.2 : o.at)), b = Math.max(5, Math.round(h * 0.16)); D.shade([[x + a + h * 0.45, y], [x + a + h * 0.45 + b, y], [x + a + b, y + h], [x + a, y + h]].map(p => [Math.max(x, Math.min(x + w, p[0])), p[1]]), 1); }
  D.shadeRect(x, y, w, 2, -1); L.hold(x, y, w, h); return t; }
/* the shop seen behind the show: ceiling lights in a row, tall shelves far off with blocks of colour */
function shop(d, w, h, o = {}) { const R = rng(o.key || 'shop' + w), g = (s) => c('glass', s); d.rect(0, 0, w, h, g(3)); d.rect(0, 0, w, Math.round(h * 0.2), g(2)); for (let x = 6 + (o.off || 0); x < w - 8; x += 34) { d.rect(x, 4, 20, 3, g(6)); d.rect(x + 3, 9, 13, 2, g(5)); }
  if (o.floor !== false) d.rect(0, Math.round(h * 0.78), w, h, g(2)); const y0 = Math.round(h * 0.3), y1 = Math.round(h * 0.78); for (let x = -4; x < w;) { const q = R.i(24, 38); if (!R.ok(o.gap || 0.2)) { d.rect(x, y0, q, y1 - y0, g(1)); for (let y = y0 + 3; y < y1 - 3; y += 8) for (let i = x + 2; i < x + q - 5;) { const e = R.i(4, 9); d.rect(i, y, Math.min(e, x + q - 2 - i), 5, c(...R.pick([['coat', 3], ['navy', 4], ['green', 3], ['yell', 1], ['glass', 4], ['red', 3]]))); i += e + 1; } } x += q + R.i(3, 9); } }
/* a frame of n panes; mullions stand in front of one long scene */
function front(L, x, y, w, h, n, o = {}) { const fr = o.frame || ['char', 2], d = L.day, t = o.t || 3; pane(L, x + t, y + t, w - 2 * t, h - 2 * t, o); const f = c(fr[0], fr[1]); d.frame(x, y, w, h, f, t); d.rect(x, y, w, 1, c(fr[0], fr[1] + 2)); for (let k = 1; k < n; k++) { const q = Math.round(x + w * k / n) - 1; d.rect(q, y, 3, h, f); d.rect(q, y + t, 1, h - 2 * t, c(fr[0], fr[1] + 2)); } if (o.transom) { d.rect(x, y + o.transom, w, 2, f); } }
module.exports = { pane, shop, front };
