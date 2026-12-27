'use strict';
/* leaf.cjs: a review sheet, 1600 dots wide: pictures at their true size, few words, and those four dots thick so that they still read on a phone.
   leaf({ title, sub, rows }) -> Sheet     a row: { cells: [{ im, w, h, box, cap, k }], gap } or { text, k } or { im }  */
const { Sheet, textW } = require('./sheet.cjs'); const W = 1600, G = 16;
const wrap = (s, w, k) => { const o = []; for (const p of String(s).split('\n')) { let c = ''; for (const q of p.split(' ')) { const t = c ? c + ' ' + q : q; if (textW(t, k) > w && c) { o.push(c); c = q; } else c = t; } o.push(c); } return o; };
function leaf({ title, sub, rows, page = 'page' }) { const K = 4, LH = 11 * K, plan = []; let y = 14; plan.push(S => S.text(title, G, 18, 'ink', 6)); y += 60; if (sub) { const l = wrap(sub, W - 2 * G, K), Y = y; plan.push(S => l.forEach((t, i) => S.text(t, G, Y + i * LH, 'ink', K))); y += l.length * LH + 6; }
  for (const r of rows) { if (r.text) { const l = wrap(r.text, W - 2 * G, r.k || K), Y = y + 4; plan.push(S => l.forEach((t, i) => S.text(t, G, Y + i * 11 * (r.k || K), r.c || 'ink', r.k || K))); y += l.length * 11 * (r.k || K) + 12; continue; }
    const cs = r.cells, free = W - 2 * G - (cs.length - 1) * G, tot = cs.reduce((a, c) => a + (c.w || (c.box ? c.box[2] * (c.k || 1) : c.im.w * (c.k || 1))), 0); let x = G + (r.left ? 0 : Math.max(0, (free - tot) / 2 | 0)), H = 0, T = 0; const Y = y; const at = [];
    for (const c of cs) { const k = c.k || 1, w = c.w || (c.box ? c.box[2] * k : c.im.w * k), h = c.h || (c.box ? c.box[3] * k : c.im.h * k), l = c.cap ? wrap(c.cap, w, K) : []; at.push([c, x, w, h, l]); H = Math.max(H, h); T = Math.max(T, l.length); x += w + G; }
    plan.push(S => { for (const [c, X, w, h, l] of at) { const y0 = Y + (r.foot ? H - h : 0); if (c.bg) S.fill(X, y0, w, h, c.bg); const iw = c.box ? c.box[2] : c.im.w, ih = c.box ? c.box[3] : c.im.h, k = c.k || 1, ox = Math.max(0, (w - iw * k) / 2 | 0), oy = c.sit ? Math.max(0, h - ih * k - 8) : Math.max(0, (h - ih * k) / 2 | 0); if (!c.bare) S.fill(X - 3, y0 - 3, w + 6, h + 6, 'ink'); if (c.bg) S.fill(X, y0, w, h, c.bg); S.lay(c.im, X + ox, y0 + oy, k, c.box || [0, 0, Math.min(iw, Math.floor(w / k)), Math.min(ih, Math.floor(h / k))]); l.forEach((t, i) => S.text(t, X, Y + H + 12 + i * LH, 'ink', K)); } });
    y += H + (T ? 14 + T * LH : 0) + (r.gap == null ? 14 : r.gap); }
  const S = new Sheet(W, y + 4, page); for (const f of plan) f(S); return S; }
module.exports = { leaf, wrap, W, G };
