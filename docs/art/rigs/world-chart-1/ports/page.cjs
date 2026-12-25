'use strict';
/* page.cjs: one review sheet for one far port, the same for all four: the way in and the plan, three key scenes, a building and a boat at their true size, and the words. */
const S = require('../lib/stage.cjs'), { leaf } = require('../lib/leaf.cjs'), { Sheet } = require('../lib/sheet.cjs'), path = require('path'), unpng = require('../lib/unpng.cjs');
const W = 776, H = 448;
/** a cell's picture on a plain card, its foot on the line */
const card = (cells, h, bg, ground) => { const R = new Sheet(W, h, bg), base = h - 26; R.fill(0, base, W, 26, ground); const im = cells.map(c => S.sprite(c)), tot = im.reduce((a, q) => a + q.w, 0), g = Math.max(8, (W - tot) / (im.length + 1) | 0); let x = g; im.forEach((q, i) => { R.lay(q, x, base - q.h + (cells[i].wet ? 14 : 8), 1, [0, 0, q.w, q.h]); x += q.w + g; }); return R; };
const pic = (id, v) => { const f = path.join(__dirname, id, v + '.png'), q = unpng(f), R = new Sheet(q.w, q.h); R.rgba.set(q.rgba); return R; };
/** m: the port's own file; its WORDS: { title, sub, caps: { approach, plan, day, weather, night, own }, lines: [..] } */
function page(m, dir) { const w = m.WORDS, box = im => [Math.max(0, (im.w - W) / 2 | 0), 0, W, Math.min(H, im.h)], P = m.plan(), show = v => { const im = pic(dir, v); return { im, box: box(im), cap: w.caps[v] }; };
  return leaf({ title: w.title, sub: w.sub, rows: [
    { cells: [show('approach'), { im: P, k: 2, box: [0, 0, 388, P.h], cap: w.caps.plan }] }, { cells: [show('day'), show('weather')] },
    { cells: [show('night'), { im: card([m.P(m.building), Object.assign(m.P(m.boat, { tide: 0 }), { wet: true })], H, m.card ? m.card[0] : '#b9c8c8', m.card ? m.card[1] : '#7a7466'), cap: w.caps.own }] },
    ...w.lines.map(t => ({ text: t })) ] }); }
module.exports = { page, card, pic };
