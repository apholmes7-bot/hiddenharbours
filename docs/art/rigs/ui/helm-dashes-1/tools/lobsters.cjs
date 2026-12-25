'use strict';
// lobsters: the nineteen lobster boats on one sheet, as a phone shows them (844 of the strip's px, packed
// round the wheel) or whole.   node tools/lobsters.cjs <out folder> [day|night] [phone|now] [disk]
const fs = require('fs'), path = require('path'), { encode, hx, mk, Canvas } = require('../lib/px.cjs'), B = require('./build.cjs'), { shower, onto } = require('../lib/show.cjs');
const [out, st = 'day', list = 'phone', from] = process.argv.slice(2), SEA = hx('#2f6079'), DARK = hx('#0b1620');
const b = from === 'disk' ? B.disk() : (() => { const q = B.build({ only: Array.from({ length: 19 }, (_, i) => String(Math.round(301 + i) / 100)).join(',') }); return q; })(), s = shower(b), ds = b.dashes.filter((d) => /^helm_dash\.lobster_(?!collector)/.test(d.id));
const W = (q) => q.reduce((a, z) => a + z.w, 0);
function cut(d) { const l = d.lists[list], full = s.dash(d, { state: st, list, caps: list === 'now' }); if (list === 'now') return full; const a = 512 - W(l.left), w = W(l.left) + 256 + W(l.right); return full.crop(Math.max(0, a - ((844 - w) >> 1)), 0, 844, 144); }
const cols = 2, im = ds.map(cut), cw = im[0].w + 14, ch = 172, rows = Math.ceil(im.length / cols), sea = st === 'night' ? DARK : SEA;
const c = onto(hx('#262b30'), cols * cw + 14, rows * ch + 8, []); im.forEach((q, i) => { const x = 14 + Math.floor(i / rows) * cw, y = 24 + (i % rows) * ch; c.rect(x, y, q.w, 144, sea); c.blit(q, x, y); });
fs.writeFileSync(path.join(out, 'lobsters_' + list + '_' + st + '.png'), encode(c.w, c.h, c.rgba())); fs.writeFileSync(path.join(out, 'lobsters_names.txt'), ds.map((d, i) => [14 + Math.floor(i / rows) * cw, 24 + (i % rows) * ch - 19, d.id.replace('helm_dash.lobster_', ''), d.hulls[0], d.paint].join('\t')).join('\n'));