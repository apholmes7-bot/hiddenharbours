'use strict';
/* page.cjs: one review sheet for one far port, the same for all four: the way in and the plan, three key scenes, a building and a boat at their true size, and the words. */
const S = require('../lib/stage.cjs'), { leaf } = require('../lib/leaf.cjs'), { Sheet } = require('../lib/sheet.cjs'), path = require('path'), unpng = require('../lib/unpng.cjs');
const { cargoLine } = require('../lib/roads.cjs'), W = 776, H = 448;
/** a cell's picture on a plain card, its foot on the line */
const card = (cells, h, bg, ground) => { const R = new Sheet(W, h, bg), base = h - 26; R.fill(0, base, W, 26, ground); const im = cells.map(c => S.sprite(c)), tot = im.reduce((a, q) => a + q.w, 0), g = Math.max(8, (W - tot) / (im.length + 1) | 0); let x = g; im.forEach((q, i) => { R.lay(q, x, base - q.h + (cells[i].wet ? 14 : 8), 1, [0, 0, q.w, q.h]); x += q.w + g; }); return R; };
const pic = (id, v) => { const f = path.join(__dirname, id, v + '.png'), q = unpng(f), R = new Sheet(q.w, q.h); R.rgba.set(q.rgba); return R; };
/** a piece as a black shape, half its true size; and any picture cut to what is in it */
const half = c => { const q = S.shape(c, '#1c2226'), w = q.w >> 1, h = q.h >> 1, o = new Sheet(w, h); o.rgba.fill(0); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { let n = 0; for (const [u, v] of [[0, 0], [1, 0], [0, 1], [1, 1]]) if (q.rgba[((y * 2 + v) * q.w + x * 2 + u) * 4 + 3]) n++; if (n > 1) o.rgba.set([28, 34, 38, 255], (y * w + x) * 4); } return o; };
const cropped = q => { let x0 = q.w, x1 = 0, y0 = q.h, y1 = 0; for (let i = 0; i < q.w * q.h; i++) if (q.rgba[i * 4 + 3]) { x0 = Math.min(x0, i % q.w); x1 = Math.max(x1, i % q.w); y0 = Math.min(y0, i / q.w | 0); y1 = Math.max(y1, i / q.w | 0); } const R = new Sheet(x1 - x0 + 1, y1 - y0 + 1); R.rgba.fill(0); R.lay(q, 0, 0, 1, [x0, y0, R.w, R.h]); return R; };
/** a plan much taller than the way in leaves room under it: the port's own shapes in black stand there */
const under = (m, im, h) => { const top = H + 6, R = new Sheet(W, h, '#c9cfc6'), q = m.shapes.filter(n => n !== m.boat).map(n => m.P(n)).concat(m.P(m.boat, { tide: 0 })).map(half).map(cropped), g = Math.floor((W - q.reduce((a, c) => a + c.w, 0)) / (q.length + 1)), base = h - 30; if (g < 6 || Math.max(...q.map(c => c.h)) > base - top - 6) return null; R.lay(im, 0, 0, 1, box(im)); R.fill(0, H, W, 6, 'ink'); R.fill(0, base, W, 30, '#8f9488'); let x = g; for (const c of q) { R.lay(c, x, base - c.h + 5, 1, [0, 0, c.w, c.h]); x += c.w + g; } return R; };
const box = im => [Math.max(0, (im.w - W) / 2 | 0), 0, W, Math.min(H, im.h)];
/** m: the port's own file; its WORDS: { title, sub, caps: { approach, plan, day, weather, night, own }, lines: [..] } */
function page(m, dir) { const w = m.WORDS, P = m.plan(), first = P.h * 2 - H > 150 && under(m, pic(dir, 'approach'), P.h * 2), show = v => { const im = pic(dir, v); return { im, box: box(im), cap: w.caps[v] }; };
  return leaf({ title: w.title, sub: w.sub, rows: [
    { cells: [first ? { im: first, cap: w.caps.approach } : show('approach'), { im: P, k: 2, box: [0, 0, 388, P.h], cap: w.caps.plan }] }, { cells: [show('day'), show('weather')] },
    { cells: [show('night'), { im: card([m.P(m.building), Object.assign(m.P(m.boat, { tide: 0 }), { wet: true })], H, m.card ? m.card[0] : '#b9c8c8', m.card ? m.card[1] : '#7a7466'), cap: w.caps.own }] },
    ...w.lines.concat(cargoLine(m.id)).map(t => ({ text: t })) ] }); }
module.exports = { page, card, pic, half, cropped };
