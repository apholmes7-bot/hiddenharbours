'use strict';
/* draw.cjs: one variant to pixels and to its gameplay facts. Shared by the bake, the checks and the review sheets. */
const crypto = require('crypto');
const { DAY, NIGHT } = require('./plan.cjs');
const SE40 = Math.sin(40 * Math.PI / 180), r3 = (v) => Math.round(v * 1000) / 1000;
const sha = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
/* opts: the variant's own, or another set (the review's "before") */
function render(ctx, v, o) { o = o || {}; const sky = ctx.WeatherSky.at(o.night ? NIGHT : DAY), opts = Object.assign({ sky }, o.opts || v.opts, o.night ? { need: 1 } : {});
  const R = v.route === 'setPieces' ? ctx.NmcSetPieces.render(v.kind, v.dir, opts) : ctx.NmcStores.render(v.kind, v.dir, opts);
  return { w: R.w, h: R.h, px: R.px, py: R.py, rgba: R.rgba }; }
/* plan metres (e east, n north at the model's own dir 4) to the world offset of the piece as its row faces it */
function turn(dir) { const f = (dir - 4) * Math.PI / 4, c = Math.cos(f), s = Math.sin(f); return (e, n) => [r3(e * c - n * s), r3(e * s + n * c)]; }
const rect = (e0, e1, n0, n1) => [[e0, n0], [e1, n0], [e1, n1], [e0, n1]];
/* the footprint boxes a piece blocks, in plan metres, from the model's own dims (not walk-tested: see the README) */
function blocks(v, C) { const d = C.dims || {}, o = v.opts, w = d.w || 1, dd = d.d || 1, p = v.piece;
  if (p === 'msBlock') return [rect(-w / 2, w / 2, 0, dd)];
  if (p === 'grocery' || p === 'lumber') { const b = [rect(-w / 2, w / 2, -dd / 2, dd / 2)]; if (d.wing) b.push(rect(d.wing.e0, d.wing.e1, d.wing.n0, d.wing.n1)); return b; }
  if (p === 'lumberShed') { const lane = d.lane || 7; return [rect(-w / 2, -lane / 2, -dd / 2, dd / 2), rect(lane / 2, w / 2, -dd / 2, dd / 2)]; }
  if (p === 'fence' || p === 'picketFence') { const L = o.len || w, g = o.gate ? (p === 'fence' ? o.gate : [o.gate[0] - L / 2, o.gate[1] - L / 2]) : null;
    return g ? [rect(-L / 2, g[0], -0.1, 0.1), rect(g[1], L / 2, -0.1, 0.1)] : [rect(-L / 2, L / 2, -0.1, 0.1)]; }
  if (p === 'msPatio') return [rect(-w / 2, w / 2, -dd / 2, -dd / 2 + 0.1), rect(-w / 2, -w / 2 + 0.1, -dd / 2, dd / 2), rect(w / 2 - 0.1, w / 2, -dd / 2, dd / 2)];
  if (p === 'msCar') { const L = o.body === 'suv' ? 4.6 : o.body === 'sedan' ? 4.75 : 4.15; return [rect(-0.95, 0.95, -L / 2, L / 2)]; }
  if (p === 'msBandstand' || p === 'msFountain') { const r = (o.r || (p === 'msFountain' ? 1.8 : 2.7)) + 0.2; return [rect(-r, r, -r, r)]; }
  if (p === 'msProp' && o.k === 'grate') return [];
  return [rect(-w / 2, w / 2, -dd / 2, dd / 2)]; }
/* the model behind a stores-route variant: its dims, stations, lamps and emitters */
function model(ctx, v) { const NS = ctx.NmcStores, C = { s: NS.resolve(v.kind, v.opts), out: [], lamps: [], st: [], dir: v.dir, floor: 0, indoor: null, win: 0 }; NS.B[v.kind](C); return C; }
function facts(ctx, v, im) { const T = turn(v.dir), S = 32;
  const toPx = (x, y, z) => [Math.round(im.px + x * S), Math.round(im.py - (y * SE40 + (z || 0) * Math.cos(40 * Math.PI / 180)) * S)];
  if (v.route === 'setPieces') { const g = ctx.NmcSetPieces.gameplay(v.kind, v.opts); return { from: 'NmcSetPieces.gameplay, unchanged (the piece’s own frame)', kitGameplay: g, lit: false, height: g.bounds ? g.bounds.z[1] : null }; }
  const C = model(ctx, v), polys = blocks(v, C).map(q => q.map(([e, n]) => T(e, n))), ys = polys.flat().map(p => p[1]), south = ys.length ? Math.min(...ys) : 0, h = (C.dims && C.dims.h) || 0;
  const ems = new Set(C.out.map(f => f.em).filter(Boolean)), wins = [...ems].filter(e => /^(win|dim):/.test(e)).length;
  return { from: 'the model’s dims, turned to the row’s facing', height: r3(h), walk: !polys.length ? 'walkable' : h > 0.5 ? 'solid' : 'low',
    colliders: polys.map(pts => ({ type: 'polygon', blocks: 'walk', pts })),
    sort: { southEdgeMetres: r3(south), pivotToSouthEdgePx: Math.round(-south * SE40 * S), note: 'the piece sorts on its south edge: SortY = the row’s y + southEdgeMetres' },
    stations: C.st.map(q => { const a = T(q.at[0], q.at[1]), s = q.stand ? T(q.stand[0], q.stand[1]) : null; return { id: q.id, verb: q.verb, at: a, stand: s, atPx: toPx(a[0], a[1], q.at[2] || 0) }; }),
    lights: C.lamps.map(l => { const a = T(-l.p[0], -l.p[1]); return { at: a, z: r3(l.p[2]), colour: l.c, strength: l.I, radiusMetres: l.r, atPx: toPx(a[0], a[1], l.p[2]) }; }),
    windows: wins, emitters: [...new Set([...ems].map(e => e.split(':')[0]))].sort(), lit: C.lamps.length > 0 || ems.size > 0,
    words: [...new Set(C.out.map(f => f.tag).filter(t => t && t.startsWith('words.')))].map(t => ({ id: t.slice(6), board: 'blank: no ruled wording' })) }; }
/* true where an opaque pixel touches a clear one or the picture's edge */
function edgePixels(im, each) { const { w, h, rgba } = im; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (rgba[i + 3] === 0) continue;
  if (x === 0 || y === 0 || x === w - 1 || y === h - 1 || !rgba[i - 1] || !rgba[i + 7] || !rgba[i - w * 4 + 3] || !rgba[i + w * 4 + 3]) each(rgba[i], rgba[i + 1], rgba[i + 2], x, y); } }
function ink(im) { let x0 = im.w, x1 = -1, y0 = im.h, y1 = -1, n = 0, part = 0; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = im.rgba[(y * im.w + x) * 4 + 3]; if (!a) continue; n++; if (a !== 255) part++; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { n, part, x0, x1, y0, y1 }; }
module.exports = { render, facts, model, turn, sha, edgePixels, ink, SE40, r3 };
