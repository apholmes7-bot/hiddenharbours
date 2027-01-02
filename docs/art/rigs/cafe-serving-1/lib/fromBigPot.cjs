'use strict';
/* fromBigPot.cjs: three pictures that only The Big Pot's own builders can draw (docs/art/rigs/shops-you-fit-out-1, or the folder in HH_BIGPOT_KIT): the big pot without the ladle
   that stands in it, for while a hand has it, and the sink with its east end free and the water in the basin before the one who washes. */
const path = require('path'), fs = require('fs'), KIT = process.env.HH_BIGPOT_KIT || path.resolve(__dirname, '../../shops-you-fit-out-1');
const there = () => fs.existsSync(path.join(KIT, 'lib/host.cjs'));
function make() { const H = require(path.join(KIT, 'lib/host.cjs')), D = require(path.join(KIT, 'lib/draw.cjs')), ctx = H.load(), SF = ctx.ShopFittings, out = {};
  const strip = (C, hs) => { const q = D.sameCell(hs.map((h) => D.trim(D.draw(ctx, [{ C }], { heading: h })))), c = q[0], W = c.w * q.length, rgba = new Uint8Array(W * c.h * 4); q.forEach((u, i) => { for (let y = 0; y < c.h; y++) rgba.set(u.rgba.subarray(y * c.w * 4, (y + 1) * c.w * 4), (y * W + i * c.w) * 4); }); return { W, H: c.h, px: c.px, py: c.py, cell: [c.w, c.h], rgba }; };
  const pot = SF.make('bpBigPot', {}); pot.out = pot.out.filter((f) => f.tag !== 'ladle'); out.BigPot_ladleOut = strip(pot, [0, 1, 2, 3, 4, 5, 6, 7]);
  const sink = SF.make('dishSink', {}); sink.stamps.length = 0; const b = sink.out.filter((f) => f.tag === 'bowl'), m = b.map((f) => f.mat); b.forEach((f, i) => { f.mat = m[(i + 1) % m.length]; }); out.Sink_clear = strip(sink, [0]); return out; }
module.exports = { there, make };
