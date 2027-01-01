'use strict';
/* pieces.cjs: the pictures of a piece. body(id, o, h): the piece itself; wares(id, o, h): only the goods one can see on it, so that one goods picture
   serves every finish. whole = body with wares laid over it at the same pivot. */
const H = require('./host.cjs'), D = require('../../shops-you-fit-out-1/lib/draw.cjs'); const ctx = H.load(), P = ctx.ShopPieces, memo = new Map();
const KEY = D.tint('#ff00ff'), paint = (C, h, o) => D.draw(ctx, [{ C }], Object.assign({ heading: h }, o));
const body = (id, o, h) => { const k = JSON.stringify([id, o.finish, o.state, h]); if (!memo.has(k)) memo.set(k, D.trim(paint(P.make(id, { finish: o.finish, state: o.state }), h))); return memo.get(k); };
function wares(id, o, h) { const k = JSON.stringify(['w', id, o.goods, o.fill, h]); if (!memo.has(k)) { const C = P.make(id, { goods: o.goods, fill: o.fill }); C.out = C.out.map((f, i) => i < C.bodyFaces ? Object.assign({}, f, { mat: 'smKey', paint: null, tex: null, cv: null, em: 0 }) : f); C.stamps = C.stamps.map((t, i) => i < C.bodyStamps ? Object.assign({}, t, { px: t.px.map((q) => q && ['smKey', 0]) }) : t);
  const im = paint(C, h, { clean: false }); for (let i = 0; i < im.rgba.length; i += 4) if (im.rgba[i] === KEY[0] && im.rgba[i + 1] === KEY[1] && im.rgba[i + 2] === KEY[2]) im.rgba.fill(0, i, i + 4); memo.set(k, D.trim(im)); } return memo.get(k); }
function lay(a, b) { const [x, y] = D.sameCell([a, b]), o = { w: x.w, h: x.h, px: x.px, py: x.py, rgba: x.rgba.slice(), night: x.night.slice() }; for (let i = 0; i < y.rgba.length; i += 4) if (y.rgba[i + 3]) o.rgba.set(y.rgba.subarray(i, i + 4), i); return o; }
const whole = (id, o, h) => o.fill ? lay(body(id, o, h), wares(id, o, h)) : body(id, o, h);
const mark = (id, h) => { const k = JSON.stringify(['m', id, h]); if (!memo.has(k)) { const C = ctx.ShopFittings.bag(1); P.MARK[id].build(C); memo.set(k, D.trim(paint(C, h))); } return memo.get(k); };
const borrowed = (id, way, h) => { const k = JSON.stringify(['b', id, way, h]); if (!memo.has(k)) memo.set(k, D.trim(paint(P.borrow(P.BORROWED[id][0], way), h))); return memo.get(k); };
module.exports = { H, D, ctx, P, body, wares, lay, whole, mark, borrowed };
