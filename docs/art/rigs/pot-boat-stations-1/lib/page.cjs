'use strict';
/* Letters and frames for the review pictures.  Nothing here is part of a delivered sheet.  villager-outfits-kit's 5 by 7 capitals, three times as large:
   what a phone still shows clearly when the picture is as wide as its screen. */
const path = require('path'), { load, RIGS } = require('./load.cjs'), { D } = load(), F = require(path.join(RIGS, 'villager-outfits-kit/lib/font.cjs'));
const INK = '#23282a', PAPER = '#e4dfd2', K = 3, LINE = F.HEIGHT * K + 8;
const text = (im, s, x, y, c) => { const [r, g, b] = D.hex(c || INK); F.text(s, 0, 0, (px, py) => { for (let a = 0; a < K; a++) for (let e = 0; e < K; e++) { const X = x + px * K + a, Y = y + py * K + e; if (X >= 0 && Y >= 0 && X < im.W && Y < im.H) im.rgba.set([r, g, b, 255], (Y * im.W + X) * 4); } }); return im; };
/* lines no wider than w */
const wrap = (s, w) => { const out = ['']; for (const t of s.split(' ')) { const l = out[out.length - 1], q = l ? l + ' ' + t : t; if (l && F.width(q) * K > w) out.push(t); else out[out.length - 1] = q; } return out; };
const para = (im, s, x, y, w) => { for (const l of wrap(s, w)) { text(im, l, x, y); y += LINE; } return y; }, high = (s, w) => wrap(s, w).length * LINE;
/* pictures of one size in rows, a title over them; a row has one name, or one for each of its pictures */
function grid(title, rows, o) { const { cw, ch, gap, W } = o, lab = LINE, top = 14 + high(title, W - 16) + 8, im = D.mk(W, top + rows.length * (ch + lab + gap) + 4, D.hex(PAPER)); para(im, title, 8, 14, W - 16); D.rect(im, 8, top - 8, W - 16, 2, D.hex(INK));
  rows.forEach((r, j) => { const y = top + j * (ch + lab + gap); [].concat(r.name).forEach((s, i) => text(im, s, 8 + i * (cw + gap), y + 4)); r.pics.forEach((p, i) => { if (p) D.blit(im, p, 8 + i * (cw + gap), y + lab); }); }); return im; }
module.exports = { text, para, wrap, high, grid, LINE, INK, PAPER };
