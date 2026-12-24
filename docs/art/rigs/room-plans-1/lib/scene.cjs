'use strict';
/* scene.cjs: how a kit itself draws a storey. Its own compose is run, unmodified, and every picture it lays down is written down in the order it does it:
   [{ row: number in the list of rows, or strip: its id, x, y (of the picture's own pivot, from the room picture's pivot), pic: { w, h, px, py, rgba } }] */
const K = require('./kits.cjs');
function record(plan, n, name) {
  const D = plan.from.dialect, out = [];
  if (D === 'ground') {
    const { S, ctx, PLANS } = K.nmc(), spec = PLANS[plan.building], state = name === 'closed' ? 'closed' : name === 'festive' ? 'festive' : undefined, old = S.D.blit, calls = [], room = S.bare(ctx, spec);
    S.D.blit = (im, pic, x, y) => { calls.push({ im, pic, x, y }); }; let im; try { im = S.compose(ctx, spec, { state }); } finally { S.D.blit = old; }
    const own = calls.filter((c) => c.im === im).slice(1), rows = S.rowsOf(ctx, { rows: state === 'closed' ? spec.rows.filter((q, i) => !(spec.closedHide || []).includes(i)).concat(spec.closed || []) : state === 'festive' ? spec.rows.concat(spec.festive || []) : spec.rows }), left = new Set(rows.keys()), floor = plan.floor;
    for (const c of own) { const x = c.x + c.pic.px, y = c.y + c.pic.py; let hit = -1; for (const i of left) { const r = rows[i], X = Math.round(im.px + S.D.X(r.e)), Y = Math.round(im.py + S.D.Y(r.n, floor + (r.z || 0))); if (X === x && Y === y && (r.app ? S.appliance(ctx, r.key.slice(10), r.face, r.o.opts) : S.piece(ctx, r.row).im) === c.pic) { hit = i; break; } } if (hit < 0) for (const i of left) { const r = rows[i]; if (Math.abs(im.px + S.D.X(r.e) - x) < 1.01 && Math.abs(im.py + S.D.Y(r.n, floor + (r.z || 0)) - y) < 1.01) { hit = i; break; } } if (hit < 0) throw new Error(plan.id + ': a picture the kit draws belongs to no row'); left.delete(hit); out.push({ row: hit, x: x - im.px, y: y - im.py, pic: c.pic }); }
    return { list: out, room };
  }
  const house = D === 'house', { P, A } = house ? K.stp() : K.cmb(), H = require(require('path').join(K.RIGS, house ? 'st-peters-rooms-1' : 'cumberland-rooms-1', 'lib/host.cjs')), b = A.byId(plan.building), L = b.levels[n];
  const its = name === 'festive' ? P.items(b, n).concat(house ? P.items({ levels: { [n]: { items: b.festive[n] } } }, n) : P.rowsToItems(L.festive)) : P.items(b, n, name || undefined), bare = P.compose(b, n, { bare: true });
  let log = [], undo = [];
  const watched = its.map((it, i) => { const e = it.e, q = Object.create(Object.getPrototypeOf(it), Object.getOwnPropertyDescriptors(it)); Object.defineProperty(q, 'e', { get() { log.push({ row: i }); return e; } }); return q; });
  if (!house) for (const q of watched) if (q.host) { const i = its.indexOf(q.host); if (i >= 0) Object.defineProperty(q, 'host', { value: its[i] }); }
  let R = bare.R; if (!house) for (const s of R.strips) { const x = s.x; Object.defineProperty(s, 'x', { configurable: true, enumerable: true, get() { log.push({ strip: s.id }); return x; } }); undo.push(() => Object.defineProperty(s, 'x', { configurable: true, enumerable: true, writable: true, value: x })); }
  let old; if (house) { old = H.CV.blit; H.CV.blit = (to, s) => { if (s.id && s.n != null) log.push({ strip: s.id }); }; }
  let im; try { im = P.compose(b, n, { items: watched }); } finally { if (house) H.CV.blit = old; undo.forEach((f) => f()); }
  if (house) R = im.R; else if (im.R !== R) throw new Error(plan.id + ': the room was drawn afresh; its strips were not watched');
  const S = 32, SE = H.D.SE, CE = H.D.CE;
  for (const q of log) { if (q.strip) { const s = R.strips.find((t) => t.id === q.strip); out.push({ strip: s.id, x: s.x - R.px, y: s.y - R.py, pic: { w: s.w, h: s.h, px: 0, py: 0, rgba: s.rgba } }); continue; }
    const it = its[q.row], pic = house ? H.D.sprite(it.key, it.way, it.dir) : H.sprite(it.kk, it.way, it.o, it.f); out.push({ row: q.row, x: it.e * S, y: -(it.n * SE + (it.z || 0) * CE) * S, pic }); }
  return { list: out, room: R };
}
/* do two pictures share a drawn pixel? */
function touch(a, b) {
  const ax = Math.round(a.x - a.pic.px), ay = Math.round(a.y - a.pic.py), bx = Math.round(b.x - b.pic.px), by = Math.round(b.y - b.pic.py), x0 = Math.max(ax, bx), x1 = Math.min(ax + a.pic.w, bx + b.pic.w), y0 = Math.max(ay, by), y1 = Math.min(ay + a.pic.h, by + b.pic.h); let n = 0;
  for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) if (a.pic.rgba[((y - ay) * a.pic.w + x - ax) * 4 + 3] > 127 && b.pic.rgba[((y - by) * b.pic.w + x - bx) * 4 + 3] > 127) n++; return n;
}
module.exports = { record, touch };
