'use strict';
// show: puts a draw list from page/compose.js on a canvas, in a chosen paint, and sizes it whole.
const path = require('path'), C = require('../page/compose.js'), { Canvas, readCanvas, hx, CLS } = require('./px.cjs');
function shower(b) {
  const cache = {}, sheet = (s) => cache[s] || (cache[s] = b.sheets[s] || readCanvas(path.resolve(__dirname, '..', s)));
  const recolour = (d, paint) => { if (!d.trim || !paint || paint === d.trim.default) return null; const a = d.trim.paints[d.trim.default], z = d.trim.paints[paint], m = new Map(); for (const r of ['day', 'night', 'lamp1', 'lamp2']) a[r].forEach((c, i) => m.set(hx(c), hx(z[r][i]))); return m; };
  function run(list, w, h, map, flat) { const c = new Canvas(w, h); for (const q of list) { let s = sheet(q.sheet); if (q.trim && map) s = cache[q.sheet + '|' + [...map.values()].join()] || (cache[q.sheet + '|' + [...map.values()].join()] = s.map((v) => map.get(v) == null ? v : map.get(v))); if (q.tint) { const z = hx(q.tint), T = [z >> 16, (z >> 8) & 255, z & 255], k = q.sheet + '*' + q.tint; s = cache[k] || (cache[k] = s.map((v) => (v < 0 ? v : (Math.round((v >> 16) * T[0] / 255) << 16) | (Math.round(((v >> 8) & 255) * T[1] / 255) << 8) | Math.round((v & 255) * T[2] / 255)))); } c.cls = q.own ? 0 : CLS[q.cls] || 0; c.blit(s, q.dx, q.dy, q.sx, q.sy, q.w, q.h); } return c; }
  function dash(d, o) { o = o || {}; const w = d.kind === 'card' ? d.card.cell[0] : d.kind === 'stern' ? d.stern.canvas[0] : o.width || 1280, h = d.kind === 'card' ? d.card.cell[1] : d.kind === 'stern' ? d.stern.canvas[1] : 144; return run(C.dash(d, b.pieces, o), w, h, recolour(d, o.paint)); }
  function piece(p, st, values, slot) { const L = []; C.drawPiece(L, p, st, 0, 0, Object.assign({}, C.VALUES, values || {}), slot || null); return run(L, p.size[0], p.size[1]); }
  return { run, dash, piece, sheet };
}
function big(c, k) { const o = new Canvas(c.w * k, c.h * k); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) o.a[y * o.w + x] = c.a[((y / k) | 0) * c.w + ((x / k) | 0)]; return o; }
function onto(bg, w, h, items) { const c = new Canvas(w, h); c.rect(0, 0, w, h, bg); for (const [i, x, y] of items) if (i) c.blit(i, x, y); return c; }
module.exports = { shower, big, onto };
